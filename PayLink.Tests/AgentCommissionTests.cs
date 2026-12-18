
using PayLink.Domain.Entities;
using Xunit;

namespace PayLink.Tests;

public class AgentCommissionTests
{
    [Fact]
    public void MarkCompleted_AgentPayment_CalculatesAndCredits40PercentCommission()
    {
        var agentId = Guid.NewGuid();
        var wallet = new Wallet(Guid.NewGuid(), agentId);

        var payment = new Payment(
            Guid.NewGuid(),
            "PAY-001",
            "IDEM-001",
            Guid.NewGuid(),
            agentId,
            Guid.NewGuid(),
            "01000000000",
            100m,
            10m);

        payment.MarkFundsHeld();
        payment.MarkSentToBiller();
        payment.MarkCompleted("TX-001", true, wallet);

        Assert.Equal(4m, payment.AgentCommission);
        Assert.Equal(4m, wallet.GetAvailableBalance());
        Assert.Single(wallet.LedgerEntries);
    }

    [Fact]
    public void MarkCompleted_NonAgentPayment_HasZeroCommission()
    {
        var payment = new Payment(
            Guid.NewGuid(),
            "PAY-002",
            "IDEM-002",
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            "01000000000",
            100m,
            10m);

        payment.MarkFundsHeld();
        payment.MarkSentToBiller();
        payment.MarkCompleted("TX-002", false);

        Assert.Equal(0m, payment.AgentCommission);
    }

    [Fact]
    public void CreditCommission_DoesNotDuplicateCommissionForSamePayment()
    {
        var wallet = new Wallet(Guid.NewGuid(), Guid.NewGuid());
        var paymentId = Guid.NewGuid();

        wallet.CreditCommission(4m, paymentId, "COM-001", "Agent commission.");
        wallet.CreditCommission(4m, paymentId, "COM-001", "Agent commission.");

        Assert.Equal(4m, wallet.GetAvailableBalance());
        Assert.Single(wallet.LedgerEntries);
    }

    [Fact]
    public void MarkCompleted_AgentPayment_RejectsWalletOfAnotherUser()
    {
        var agentId = Guid.NewGuid();
        var wrongWallet = new Wallet(Guid.NewGuid(), Guid.NewGuid());

        var payment = new Payment(
            Guid.NewGuid(),
            "PAY-003",
            "IDEM-003",
            Guid.NewGuid(),
            agentId,
            Guid.NewGuid(),
            "01000000000",
            100m,
            10m);

        payment.MarkFundsHeld();
        payment.MarkSentToBiller();

        Assert.Throws<PayLink.Domain.Exceptions.DomainValidationException>(
            () => payment.MarkCompleted("TX-003", true, wrongWallet));
    }
}
