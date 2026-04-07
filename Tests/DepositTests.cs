using BankLedger.Domain.Events;

namespace BankLedger.Tests;

public class DepositTests
{
    [Fact]
    public async Task Deposit_ShouldIncreaseBalance()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");

        await service.Deposit(account.Id, 50000, "Salary");

        var updated = await service.GetAccount(account.Id);
        Assert.Equal(50000, updated!.Balance);
    }

    [Fact]
    public async Task Deposit_ShouldCreateMoneyDepositedEvent()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");

        var evt = await service.Deposit(account.Id, 10000, "Bonus");

        Assert.Equal(EventType.MoneyDeposited, evt.EventType);
        Assert.Equal(10000, evt.Amount);
        Assert.Equal(10000, evt.BalanceAfter);
        Assert.Equal("Bonus", evt.Description);
    }

    [Fact]
    public async Task MultipleDeposits_ShouldAccumulateBalance()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");

        await service.Deposit(account.Id, 10000, "First");
        await service.Deposit(account.Id, 20000, "Second");
        await service.Deposit(account.Id, 30000, "Third");

        var updated = await service.GetAccount(account.Id);
        Assert.Equal(60000, updated!.Balance);

        var events = await service.GetEvents(account.Id);
        // 3 deposits + 1 AccountCreated = 4 events
        Assert.Equal(4, events.Count);
    }

    [Fact]
    public async Task Deposit_WithIdempotencyKey_ShouldPreventDuplicate()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");

        // First deposit
        var evt1 = await service.Deposit(account.Id, 50000, "Salary", "salary-march-2026");
        // Duplicate with same key
        var evt2 = await service.Deposit(account.Id, 50000, "Salary", "salary-march-2026");

        // Should return the same event
        Assert.Equal(evt1.Id, evt2.Id);

        // Balance should be 50000, NOT 100000
        var updated = await service.GetAccount(account.Id);
        Assert.Equal(50000, updated!.Balance);
    }

    [Fact]
    public async Task Deposit_DifferentIdempotencyKeys_ShouldAllProcess()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");

        await service.Deposit(account.Id, 50000, "March", "salary-march");
        await service.Deposit(account.Id, 50000, "April", "salary-april");

        var updated = await service.GetAccount(account.Id);
        Assert.Equal(100000, updated!.Balance);
    }

    [Fact]
    public async Task Deposit_ToNonexistentAccount_ShouldThrow()
    {
        var service = TestHelper.CreateService();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.Deposit(Guid.NewGuid(), 1000, "Test")
        );
    }
}
