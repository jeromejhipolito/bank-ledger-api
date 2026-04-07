using BankLedger.Domain.Events;

namespace BankLedger.Tests;

public class TransferTests
{
    [Fact]
    public async Task Transfer_ShouldDebitSenderAndCreditReceiver()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var jerome = await service.CreateAccount("Jerome", "PHP");
        var maria = await service.CreateAccount("Maria", "PHP");
        await service.Deposit(jerome.Id, 50000, "Salary");

        await service.Transfer(jerome.Id, maria.Id, 10000, "Rent");

        var jeromeUpdated = await service.GetAccount(jerome.Id);
        var mariaUpdated = await service.GetAccount(maria.Id);
        Assert.Equal(40000, jeromeUpdated!.Balance);
        Assert.Equal(10000, mariaUpdated!.Balance);
    }

    [Fact]
    public async Task Transfer_ShouldCreateTwoEventsWithSharedCorrelationId()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var jerome = await service.CreateAccount("Jerome", "PHP");
        var maria = await service.CreateAccount("Maria", "PHP");
        await service.Deposit(jerome.Id, 50000, "Salary");

        var (debit, credit) = await service.Transfer(jerome.Id, maria.Id, 10000, "Rent");

        // Both events share the same correlationId (Saga pattern)
        Assert.NotNull(debit.CorrelationId);
        Assert.Equal(debit.CorrelationId, credit.CorrelationId);

        // Correct event types
        Assert.Equal(EventType.TransferSent, debit.EventType);
        Assert.Equal(EventType.TransferReceived, credit.EventType);

        // Correct amounts
        Assert.Equal(10000, debit.Amount);
        Assert.Equal(10000, credit.Amount);
    }

    [Fact]
    public async Task Transfer_InsufficientFunds_ShouldThrowAndNotAffectEither()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var jerome = await service.CreateAccount("Jerome", "PHP");
        var maria = await service.CreateAccount("Maria", "PHP");
        await service.Deposit(jerome.Id, 1000, "Small amount");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.Transfer(jerome.Id, maria.Id, 5000, "Too much")
        );

        // Neither account should be affected
        var jeromeUpdated = await service.GetAccount(jerome.Id);
        var mariaUpdated = await service.GetAccount(maria.Id);
        Assert.Equal(1000, jeromeUpdated!.Balance);
        Assert.Equal(0, mariaUpdated!.Balance);
    }

    [Fact]
    public async Task Transfer_WithIdempotencyKey_ShouldPreventDuplicate()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var jerome = await service.CreateAccount("Jerome", "PHP");
        var maria = await service.CreateAccount("Maria", "PHP");
        await service.Deposit(jerome.Id, 50000, "Salary");

        await service.Transfer(jerome.Id, maria.Id, 10000, "Rent", "rent-march");
        await service.Transfer(jerome.Id, maria.Id, 10000, "Rent", "rent-march"); // duplicate

        var jeromeUpdated = await service.GetAccount(jerome.Id);
        Assert.Equal(40000, jeromeUpdated!.Balance); // NOT 30000
    }

    [Fact]
    public async Task Transfer_ToNonexistentAccount_ShouldThrow()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var jerome = await service.CreateAccount("Jerome", "PHP");
        await service.Deposit(jerome.Id, 50000, "Salary");

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.Transfer(jerome.Id, Guid.NewGuid(), 10000, "Bad transfer")
        );
    }

    [Fact]
    public async Task Transfer_FromNonexistentAccount_ShouldThrow()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var maria = await service.CreateAccount("Maria", "PHP");

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.Transfer(Guid.NewGuid(), maria.Id, 10000, "Bad transfer")
        );
    }

    [Fact]
    public async Task MultipleTransfers_ShouldMaintainCorrectBalances()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var a = await service.CreateAccount("A", "PHP");
        var b = await service.CreateAccount("B", "PHP");
        var c = await service.CreateAccount("C", "PHP");
        await service.Deposit(a.Id, 100000, "Initial");

        await service.Transfer(a.Id, b.Id, 30000, "A→B");
        await service.Transfer(a.Id, c.Id, 20000, "A→C");
        await service.Transfer(b.Id, c.Id, 10000, "B→C");

        Assert.Equal(50000, (await service.GetAccount(a.Id))!.Balance);
        Assert.Equal(20000, (await service.GetAccount(b.Id))!.Balance);
        Assert.Equal(30000, (await service.GetAccount(c.Id))!.Balance);
    }
}
