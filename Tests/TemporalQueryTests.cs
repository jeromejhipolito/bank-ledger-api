namespace BankLedger.Tests;

public class TemporalQueryTests
{
    [Fact]
    public async Task GetBalanceAtTime_BeforeAnyEvents_ShouldReturnZero()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");

        // Query for a date before the account was created
        var (balance, count) = await service.GetBalanceAtTime(
            account.Id, DateTime.UtcNow.AddDays(-1));

        Assert.Equal(0, balance);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task GetBalanceAtTime_AfterAllEvents_ShouldMatchCurrentBalance()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");
        await service.Deposit(account.Id, 50000, "Salary");
        await service.Withdraw(account.Id, 10000, "Rent");

        // Query for far future — should match current balance
        var (balance, count) = await service.GetBalanceAtTime(
            account.Id, DateTime.UtcNow.AddYears(1));

        Assert.Equal(40000, balance);
        Assert.Equal(3, count); // Created + Deposit + Withdraw
    }

    [Fact]
    public async Task GetBalanceAtTime_ShouldReplayEventsUpToTimestamp()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");

        // Deposit at known times
        await service.Deposit(account.Id, 10000, "First");
        await Task.Delay(100); // small delay to ensure different timestamps
        var midpoint = DateTime.UtcNow;
        await Task.Delay(100);
        await service.Deposit(account.Id, 20000, "Second");

        // Query at midpoint should only include first deposit
        var (balanceAtMid, countAtMid) = await service.GetBalanceAtTime(account.Id, midpoint);
        Assert.Equal(10000, balanceAtMid);

        // Query at future should include both
        var (balanceNow, countNow) = await service.GetBalanceAtTime(
            account.Id, DateTime.UtcNow.AddMinutes(1));
        Assert.Equal(30000, balanceNow);
    }

    [Fact]
    public async Task GetBalanceAtTime_ForNonexistentAccount_ShouldReturnZero()
    {
        var service = TestHelper.CreateService();

        var (balance, count) = await service.GetBalanceAtTime(
            Guid.NewGuid(), DateTime.UtcNow);

        Assert.Equal(0, balance);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task EventHistory_ShouldBeOrderedMostRecentFirst()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");
        await service.Deposit(account.Id, 10000, "First");
        await service.Deposit(account.Id, 20000, "Second");

        var events = await service.GetEvents(account.Id);

        // Most recent first
        Assert.Equal("Second", events[0].Description);
        Assert.Equal("First", events[1].Description);
    }

    [Fact]
    public async Task EventHistory_ShouldRespectLimit()
    {
        var db = TestHelper.CreateDbContext();
        var service = TestHelper.CreateService(db);
        var account = await service.CreateAccount("Jerome", "PHP");
        for (int i = 0; i < 10; i++)
            await service.Deposit(account.Id, 1000, $"Deposit {i}");

        var events = await service.GetEvents(account.Id, limit: 3);

        Assert.Equal(3, events.Count);
    }
}
