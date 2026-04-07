using Microsoft.EntityFrameworkCore;
using BankLedger.Data;
using BankLedger.Services;

namespace BankLedger.Tests;

// Like Laravel's TestCase base class with RefreshDatabase trait
// Creates a fresh in-memory database for each test — fully isolated
public static class TestHelper
{
    public static LedgerDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<LedgerDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()) // Fresh DB per test
            .Options;

        var db = new LedgerDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static AccountService CreateService()
    {
        return new AccountService(CreateDbContext());
    }

    public static AccountService CreateService(LedgerDbContext db)
    {
        return new AccountService(db);
    }
}
