namespace LoanService.Api.Models;

public sealed class LoanApplication
{
    public required string ApplicationId { get; init; }
    public required string Status { get; set; }
    public decimal Amount { get; init; }
    public int TenorMonths { get; init; }
    public string? RejectionReason { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class DisbursementResultRequest
{
    public string ApplicationId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset? DisbursedAt { get; init; }
}

public sealed record ApiError(string Code, string Message, string TraceId);
