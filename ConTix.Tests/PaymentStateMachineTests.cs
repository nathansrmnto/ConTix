using ConTix.Models;
using ConTix.Services;

namespace ConTix.Tests;

[TestFixture]
public sealed class PaymentStateMachineTests
{
    [TestCase(PaymentStatus.Pending, PaymentStatus.Processing, true)]
    [TestCase(PaymentStatus.Processing, PaymentStatus.Confirmed, true)]
    [TestCase(PaymentStatus.Processing, PaymentStatus.RequiresAction, true)]
    [TestCase(PaymentStatus.RequiresAction, PaymentStatus.Processing, true)]
    [TestCase(PaymentStatus.Confirmed, PaymentStatus.Refunded, true)]
    [TestCase(PaymentStatus.Confirmed, PaymentStatus.Pending, false)]
    [TestCase(PaymentStatus.Failed, PaymentStatus.Confirmed, false)]
    public void CanTransitionEnforcesPaymentRules(
        PaymentStatus current,
        PaymentStatus target,
        bool expected)
    {
        Assert.That(PaymentStateMachine.CanTransition(current, target), Is.EqualTo(expected));
    }

    [Test]
    public void TransitionSetsCompletedTimeForTerminalState()
    {
        var payment = new Payment { Status = PaymentStatus.Processing };

        PaymentStateMachine.Transition(payment, PaymentStatus.Confirmed);

        Assert.Multiple(() =>
        {
            Assert.That(payment.Status, Is.EqualTo(PaymentStatus.Confirmed));
            Assert.That(payment.CompletedAtUtc, Is.Not.Null);
        });
    }
}
