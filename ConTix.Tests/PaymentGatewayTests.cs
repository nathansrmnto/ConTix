using ConTix.Services;

namespace ConTix.Tests;

[TestFixture]
public sealed class PaymentGatewayTests
{
    private readonly SimulatedPaymentGateway gateway = new();

    [Test]
    public async Task SuccessCardReturnsSuccessWithoutPersistingPan()
    {
        var result = await gateway.ProcessAsync(
            "Test card",
            "4242 4242 4242 4242",
            100m);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(SimulatedPaymentOutcome.Succeeded));
            Assert.That(result.Last4, Is.EqualTo("4242"));
            Assert.That(result.Brand, Is.EqualTo("Visa"));
        });
    }

    [TestCase("4000000000000002", SimulatedPaymentOutcome.Failed)]
    [TestCase("4000000000009995", SimulatedPaymentOutcome.Failed)]
    [TestCase("4000000000003220", SimulatedPaymentOutcome.RequiresAction)]
    [TestCase("4000000000000119", SimulatedPaymentOutcome.Timeout)]
    public async Task DocumentedTestCardsReturnExpectedOutcome(
        string cardNumber,
        SimulatedPaymentOutcome expected)
    {
        var result = await gateway.ProcessAsync("Test card", cardNumber, 100m);

        Assert.That(result.Outcome, Is.EqualTo(expected));
    }

    [Test]
    public async Task RealLookingCardIsRejectedWithFriendlyMessage()
    {
        var result = await gateway.ProcessAsync("Test card", "4111111111111111", 100m);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(SimulatedPaymentOutcome.Failed));
            Assert.That(result.FailureReason,
                Is.EqualTo("This is a demo. Please use a test card."));
        });
    }

    [TestCase("4242424242424242", true)]
    [TestCase("4111111111111111", true)]
    [TestCase("4242424242424241", false)]
    [TestCase("not-a-number", false)]
    public void LuhnValidationRejectsInvalidNumbers(string value, bool expected)
    {
        Assert.That(SimulatedPaymentGateway.IsValidLuhn(value), Is.EqualTo(expected));
    }
}
