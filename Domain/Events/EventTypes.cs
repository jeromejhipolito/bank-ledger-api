namespace BankLedger.Domain.Events;

// These are all the things that can happen to an account
// In Laravel terms: think of these as event classes in app/Events/
public enum EventType
{
    AccountCreated,
    MoneyDeposited,
    MoneyWithdrawn,
    TransferSent,
    TransferReceived
}

// This is the event store record — every row is an immutable fact
// Like a git commit: once written, never changed or deleted
public class AccountEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();          // Primary key (like $table->uuid('id'))
    public Guid AccountId { get; set; }                      // Which account this happened to
    public EventType EventType { get; set; }                 // What happened
    public decimal Amount { get; set; }                      // How much
    public decimal BalanceAfter { get; set; }                // Running balance after this event
    public string? Description { get; set; }                 // Human-readable note
    public string? IdempotencyKey { get; set; }              // Prevent duplicate processing
    public Guid? CorrelationId { get; set; }                 // Links transfer pairs together
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
