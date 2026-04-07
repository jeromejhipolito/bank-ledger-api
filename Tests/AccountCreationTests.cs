using BankLedger.Domain.Events;

namespace BankLedger.Tests;

// [Fact] = a single test case (like it() in Jest or test() in Pest)
// [Theory] = parameterized test (like it.each() in Jest or dataset() in Pest)

public class AccountCreationTests
{
    [Fact]
    public async Task CreateAccount_ShouldReturnAccountWithZeroBalance()
    {
        // Arrange (setup)
        var service = TestHelper.CreateService();

        // Act (execute)
        var account = await service.CreateAccount("Jerome", "PHP");

        // Assert (verify)
        Assert.NotNull(account);
        Assert.Equal("Jerome", account.Name);
        Assert.Equal("PHP", account.Currency);
        Assert.Equal(0, account.Balance);
        Assert.True(account.IsActive);
    }

    [Fact]
    public async Task CreateAccount_ShouldGenerateAccountCreatedEvent()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);

        var account = await service.CreateAccount("Maria", "USD");

        var events = await service.GetEvents(account.Id);
        Assert.Single(events);                                        // Exactly 1 event
        Assert.Equal(EventType.AccountCreated, events[0].EventType);
        Assert.Equal(0, events[0].Amount);
        Assert.Equal(0, events[0].BalanceAfter);
        Assert.Contains("Maria", events[0].Description!);
    }

    [Theory]
    [InlineData("PHP")]
    [InlineData("USD")]
    [InlineData("EUR")]
    public async Task CreateAccount_ShouldSupportMultipleCurrencies(string currency)
    {
        var service = TestHelper.CreateService();

        var account = await service.CreateAccount("Test", currency);

        Assert.Equal(currency, account.Currency);
    }

    [Fact]
    public async Task CreateMultipleAccounts_ShouldHaveUniqueIds()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);

        var account1 = await service.CreateAccount("Account 1", "PHP");
        var account2 = await service.CreateAccount("Account 2", "PHP");

        Assert.NotEqual(account1.Id, account2.Id);
    }

    [Fact]
    public async Task GetAllAccounts_ShouldReturnOnlyActiveAccounts()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);

        await service.CreateAccount("Active 1", "PHP");
        await service.CreateAccount("Active 2", "PHP");

        var accounts = await service.GetAllAccounts();
        Assert.Equal(2, accounts.Count);
    }
}
