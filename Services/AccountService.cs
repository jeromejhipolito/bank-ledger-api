using Microsoft.EntityFrameworkCore;
using BankLedger.Data;
using BankLedger.Domain.Events;
using BankLedger.Domain.Models;

namespace BankLedger.Services;

// This is like app/Services/AccountService.php in Laravel
// All business logic lives here — controllers stay thin

public class AccountService
{
    private readonly LedgerDbContext _db;

    // Constructor injection — like Laravel's __construct(LedgerDbContext $db)
    // .NET resolves this automatically from the DI container (like Laravel's service container)
    public AccountService(LedgerDbContext db)
    {
        _db = db;
    }

    // CREATE ACCOUNT
    public async Task<Account> CreateAccount(string name, string currency)
    {
        var account = new Account
        {
            Name = name,
            Currency = currency
        };

        var evt = new AccountEvent
        {
            AccountId = account.Id,
            EventType = EventType.AccountCreated,
            Amount = 0,
            BalanceAfter = 0,
            Description = $"Account created: {name}"
        };

        _db.Accounts.Add(account);        // Like: Account::create([...])
        _db.Events.Add(evt);              // Like: AccountEvent::create([...])
        await _db.SaveChangesAsync();     // Like: DB::commit() — saves both in one transaction

        return account;
    }

    // DEPOSIT — with idempotency check
    public async Task<AccountEvent> Deposit(Guid accountId, decimal amount, string? description = null, string? idempotencyKey = null)
    {
        // Idempotency check — same pattern as your MerchantFlow
        if (idempotencyKey != null)
        {
            var existing = await _db.Events
                .FirstOrDefaultAsync(e => e.IdempotencyKey == idempotencyKey);
            if (existing != null) return existing;  // Already processed, return same result
        }

        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new KeyNotFoundException("Account not found");

        account.Balance += amount;
        account.UpdatedAt = DateTime.UtcNow;

        var evt = new AccountEvent
        {
            AccountId = accountId,
            EventType = EventType.MoneyDeposited,
            Amount = amount,
            BalanceAfter = account.Balance,
            Description = description ?? "Deposit",
            IdempotencyKey = idempotencyKey
        };

        _db.Events.Add(evt);
        await _db.SaveChangesAsync();

        return evt;
    }

    // WITHDRAW — with balance check
    public async Task<AccountEvent> Withdraw(Guid accountId, decimal amount, string? description = null, string? idempotencyKey = null)
    {
        if (idempotencyKey != null)
        {
            var existing = await _db.Events
                .FirstOrDefaultAsync(e => e.IdempotencyKey == idempotencyKey);
            if (existing != null) return existing;
        }

        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new KeyNotFoundException("Account not found");

        if (account.Balance < amount)
            throw new InvalidOperationException("Insufficient funds");

        account.Balance -= amount;
        account.UpdatedAt = DateTime.UtcNow;

        var evt = new AccountEvent
        {
            AccountId = accountId,
            EventType = EventType.MoneyWithdrawn,
            Amount = amount,
            BalanceAfter = account.Balance,
            Description = description ?? "Withdrawal",
            IdempotencyKey = idempotencyKey
        };

        _db.Events.Add(evt);
        await _db.SaveChangesAsync();

        return evt;
    }

    // TRANSFER — Saga pattern (debit + credit as a unit)
    public async Task<(AccountEvent debit, AccountEvent credit)> Transfer(
        Guid fromAccountId, Guid toAccountId, decimal amount, string? description = null, string? idempotencyKey = null)
    {
        if (idempotencyKey != null)
        {
            var existing = await _db.Events
                .FirstOrDefaultAsync(e => e.IdempotencyKey == idempotencyKey);
            if (existing != null)
            {
                var pair = await _db.Events
                    .Where(e => e.CorrelationId == existing.CorrelationId)
                    .OrderBy(e => e.CreatedAt)
                    .ToListAsync();
                return (pair[0], pair[1]);
            }
        }

        var fromAccount = await _db.Accounts.FindAsync(fromAccountId)
            ?? throw new KeyNotFoundException("Source account not found");
        var toAccount = await _db.Accounts.FindAsync(toAccountId)
            ?? throw new KeyNotFoundException("Destination account not found");

        if (fromAccount.Balance < amount)
            throw new InvalidOperationException("Insufficient funds");

        var correlationId = Guid.NewGuid();  // Links the debit + credit together

        // Debit (sender)
        fromAccount.Balance -= amount;
        fromAccount.UpdatedAt = DateTime.UtcNow;

        var debitEvent = new AccountEvent
        {
            AccountId = fromAccountId,
            EventType = EventType.TransferSent,
            Amount = amount,
            BalanceAfter = fromAccount.Balance,
            Description = description ?? $"Transfer to {toAccount.Name}",
            IdempotencyKey = idempotencyKey,
            CorrelationId = correlationId
        };

        // Credit (receiver)
        toAccount.Balance += amount;
        toAccount.UpdatedAt = DateTime.UtcNow;

        var creditEvent = new AccountEvent
        {
            AccountId = toAccountId,
            EventType = EventType.TransferReceived,
            Amount = amount,
            BalanceAfter = toAccount.Balance,
            Description = description ?? $"Transfer from {fromAccount.Name}",
            CorrelationId = correlationId
        };

        _db.Events.AddRange(debitEvent, creditEvent);
        await _db.SaveChangesAsync();  // Both events saved atomically

        return (debitEvent, creditEvent);
    }

    // TEMPORAL QUERY — "What was the balance at a specific point in time?"
    // This is the killer feature of event sourcing
    public async Task<(decimal balance, int eventCount)> GetBalanceAtTime(Guid accountId, DateTime asOf)
    {
        var events = await _db.Events
            .Where(e => e.AccountId == accountId && e.CreatedAt <= asOf)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync();

        if (!events.Any())
            return (0, 0);

        // The last event before the timestamp has the running balance
        var lastEvent = events.Last();
        return (lastEvent.BalanceAfter, events.Count);
    }

    // GET ACCOUNT with event history
    public async Task<Account?> GetAccount(Guid id) =>
        await _db.Accounts.FindAsync(id);

    // GET ALL ACCOUNTS
    public async Task<List<Account>> GetAllAccounts() =>
        await _db.Accounts.Where(a => a.IsActive).ToListAsync();

    // GET EVENT HISTORY for an account
    public async Task<List<AccountEvent>> GetEvents(Guid accountId, int limit = 50) =>
        await _db.Events
            .Where(e => e.AccountId == accountId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(limit)
            .ToListAsync();
}
