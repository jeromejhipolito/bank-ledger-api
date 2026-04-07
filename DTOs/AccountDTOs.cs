using System.ComponentModel.DataAnnotations;

namespace BankLedger.DTOs;

// Request DTOs = Laravel FormRequest classes
// The [Required] attribute = 'required' validation rule

public record CreateAccountRequest(
    [Required] string Name,
    string Currency = "USD"
);

public record DepositRequest(
    [Required][Range(0.01, double.MaxValue)] decimal Amount,
    string? Description,
    string? IdempotencyKey                                   // Prevent duplicate deposits
);

public record WithdrawRequest(
    [Required][Range(0.01, double.MaxValue)] decimal Amount,
    string? Description,
    string? IdempotencyKey
);

public record TransferRequest(
    [Required] Guid ToAccountId,
    [Required][Range(0.01, double.MaxValue)] decimal Amount,
    string? Description,
    string? IdempotencyKey
);

// Response DTOs = Laravel API Resources (JsonResource)
public record AccountResponse(
    Guid Id,
    string Name,
    decimal Balance,
    string Currency,
    bool IsActive,
    DateTime CreatedAt
);

public record EventResponse(
    Guid Id,
    string EventType,
    decimal Amount,
    decimal BalanceAfter,
    string? Description,
    Guid? CorrelationId,
    DateTime CreatedAt
);

public record BalanceAtTimeResponse(
    Guid AccountId,
    decimal Balance,
    DateTime AsOf,
    int EventCount
);
