using ConTix.Models;

namespace ConTix.Services;

public enum SimulatedPaymentOutcome
{
    Succeeded,
    RequiresAction,
    Failed,
    Timeout
}

public sealed record PaymentGatewayResult(
    SimulatedPaymentOutcome Outcome,
    string? FailureReason = null,
    string? Brand = null,
    string? Last4 = null);

public interface IPaymentGateway
{
    Task<PaymentGatewayResult> ProcessAsync(
        string method,
        string? testCardNumber,
        decimal amount,
        CancellationToken cancellationToken = default);
}

public sealed class SimulatedPaymentGateway : IPaymentGateway
{
    public Task<PaymentGatewayResult> ProcessAsync(
        string method,
        string? testCardNumber,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        if (method == "E-wallet")
        {
            return Task.FromResult(new PaymentGatewayResult(
                SimulatedPaymentOutcome.Succeeded,
                Brand: "Simulated E-wallet"));
        }
        if (method == "Bank transfer")
        {
            return Task.FromResult(new PaymentGatewayResult(
                SimulatedPaymentOutcome.RequiresAction,
                FailureReason: "Awaiting simulated transfer confirmation."));
        }
        if (method != "Test card")
        {
            return Task.FromResult(new PaymentGatewayResult(
                SimulatedPaymentOutcome.Failed,
                FailureReason: "Unsupported simulated payment method."));
        }

        var digits = testCardNumber?.Replace(" ", string.Empty).Replace("-", string.Empty);
        if (!IsValidLuhn(digits))
        {
            return Task.FromResult(new PaymentGatewayResult(
                SimulatedPaymentOutcome.Failed,
                FailureReason: "This is a demo. Please use a test card."));
        }

        var result = digits switch
        {
            "4242424242424242" => new PaymentGatewayResult(
                SimulatedPaymentOutcome.Succeeded,
                Brand: "Visa",
                Last4: "4242"),
            "4000000000000002" => new PaymentGatewayResult(
                SimulatedPaymentOutcome.Failed,
                FailureReason: "Declined: insufficient funds."),
            "4000000000009995" => new PaymentGatewayResult(
                SimulatedPaymentOutcome.Failed,
                FailureReason: "Declined by the simulated issuer."),
            "4000000000003220" => new PaymentGatewayResult(
                SimulatedPaymentOutcome.RequiresAction,
                Brand: "Visa",
                Last4: "3220"),
            "4000000000000119" => new PaymentGatewayResult(
                SimulatedPaymentOutcome.Timeout,
                FailureReason: "Simulated network timeout."),
            _ => new PaymentGatewayResult(
                SimulatedPaymentOutcome.Failed,
                FailureReason: "This is a demo. Please use a test card.")
        };
        return Task.FromResult(result);
    }

    public static bool IsValidLuhn(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 12)
        {
            return false;
        }

        var sum = 0;
        var doubleDigit = false;
        for (var index = value.Length - 1; index >= 0; index--)
        {
            if (!char.IsDigit(value[index]))
            {
                return false;
            }

            var digit = value[index] - '0';
            if (doubleDigit)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }
            sum += digit;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }
}
