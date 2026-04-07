using BankLedger.Domain.Events;

namespace BankLedger.Tests;

public class WithdrawTests
{
    [Fact]
    public async Task Withdraw_ShouldDecreaseBalance()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");
        await service.Deposit(account.Id, 50000, "Salary");

        await service.Withdraw(account.Id, 10000, "Rent");

        var updated = await service.GetAccount(account.Id);
        Assert.Equal(40000, updated!.Balance);
    }

    [Fact]
    public async Task Withdraw_ShouldCreateMoneyWithdrawnEvent()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");
        await service.Deposit(account.Id, 50000, "Salary");

        var evt = await service.Withdraw(account.Id, 10000, "Rent");

        Assert.Equal(EventType.MoneyWithdrawn, evt.EventType);
        Assert.Equal(10000, evt.Amount);
        Assert.Equal(40000, evt.BalanceAfter);
    }

    [Fact]
    public async Task Withdraw_InsufficientFunds_ShouldThrow()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");
        await service.Deposit(account.Id, 1000, "Small deposit");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.Withdraw(account.Id, 5000, "Too much")
        );
        Assert.Equal("Insufficient funds", ex.Message);
    }

    [Fact]
    public async Task Withdraw_ExactBalance_ShouldSucceed()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");
        await service.Deposit(account.Id, 10000, "Deposit");

        await service.Withdraw(account.Id, 10000, "Withdraw all");

        var updated = await service.GetAccount(account.Id);
        Assert.Equal(0, updated!.Balance);
    }

    [Fact]
    public async Task Withdraw_WithIdempotencyKey_ShouldPreventDuplicate()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");
        await service.Deposit(account.Id, 50000, "Salary");

        await service.Withdraw(account.Id, 10000, "Rent", "rent-march");
        await service.Withdraw(account.Id, 10000, "Rent", "rent-march"); // duplicate

        var updated = await service.GetAccount(account.Id);
        Assert.Equal(40000, updated!.Balance); // NOT 30000
    }

    [Fact]
    public async Task Withdraw_FromNonexistentAccount_ShouldThrow()
    {
        var service = TestHelper.CreateService();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.Withdraw(Guid.NewGuid(), 1000, "Test")
        );
    }
}
