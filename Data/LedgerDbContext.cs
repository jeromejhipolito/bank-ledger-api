using Microsoft.EntityFrameworkCore;
using BankLedger.Domain.Events;
using BankLedger.Domain.Models;

namespace BankLedger.Data;

// DbContext = your database connection + table definitions
// In Laravel: this combines DatabaseServiceProvider + all your migrations
// Think of it as: "Here are all my tables and how they're configured"
public class LedgerDbContext : DbContext
{
    public LedgerDbContext(DbContextOptions<LedgerDbContext> options) : base(options) { }

    // Each DbSet = one database table (like one Eloquent model)
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountEvent> Events => Set<AccountEvent>();

    // OnModelCreating = your migration's Schema::create() calls
    // This is where you define indexes, constraints, defaults
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Account table config
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.Id);                         // Primary key
            entity.Property(e => e.Name).HasMaxLength(200);   // Like: $table->string('name', 200)
            entity.Property(e => e.Balance)
                .HasPrecision(18, 2);                         // Like: $table->decimal('balance', 18, 2)
            entity.Property(e => e.Currency).HasMaxLength(3);
        });

        // Event store table config — this is the core of event sourcing
        modelBuilder.Entity<AccountEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.BalanceAfter).HasPrecision(18, 2);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IdempotencyKey).HasMaxLength(100);

            // Indexes for fast queries
            entity.HasIndex(e => e.AccountId);                           // Find events by account
            entity.HasIndex(e => e.CreatedAt);                           // Temporal queries
            entity.HasIndex(e => e.IdempotencyKey).IsUnique()            // Prevent duplicates
                .HasFilter("[IdempotencyKey] IS NOT NULL");              // SQL Server syntax for partial index
            entity.HasIndex(e => e.CorrelationId);                       // Find transfer pairs
        });
    }
}
