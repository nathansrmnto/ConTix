using ConTix.Models;

namespace ConTix.Services;

public static class PaymentStateMachine
{
    public static bool CanTransition(PaymentStatus current, PaymentStatus target)
    {
        return (current, target) switch
        {
            (PaymentStatus.Pending, PaymentStatus.Processing) => true,
            (PaymentStatus.Pending, PaymentStatus.Failed) => true,
            (PaymentStatus.Processing, PaymentStatus.RequiresAction) => true,
            (PaymentStatus.Processing, PaymentStatus.Confirmed) => true,
            (PaymentStatus.Processing, PaymentStatus.Failed) => true,
            (PaymentStatus.Processing, PaymentStatus.Expired) => true,
            (PaymentStatus.RequiresAction, PaymentStatus.Processing) => true,
            (PaymentStatus.RequiresAction, PaymentStatus.Failed) => true,
            (PaymentStatus.RequiresAction, PaymentStatus.Expired) => true,
            (PaymentStatus.Confirmed, PaymentStatus.Refunded) => true,
            (PaymentStatus.Confirmed, PaymentStatus.PartiallyRefunded) => true,
            _ => false
        };
    }

    public static void Transition(Payment payment, PaymentStatus target)
    {
        if (!CanTransition(payment.Status, target))
        {
            throw new InvalidOperationException(
                $"A payment cannot move from {payment.Status} to {target}.");
        }

        payment.Status = target;
        if (target is PaymentStatus.Confirmed or PaymentStatus.Failed or
            PaymentStatus.Expired or PaymentStatus.Refunded or
            PaymentStatus.PartiallyRefunded)
        {
            payment.CompletedAtUtc = DateTime.UtcNow;
        }
    }
}
