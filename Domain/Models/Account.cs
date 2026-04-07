namespace BankLedger.Domain.Models;

// This is the "projected" view — rebuilt from events
// Like a materialized view or cache of the current state
// In Laravel: this would be your Eloquent model
public class Account
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;        // Account holder name
    public decimal Balance { get; set; } = 0;                // Current balance (computed from events)
    public string Currency { get; set; } = "USD";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
