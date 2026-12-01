using System.ComponentModel.DataAnnotations;

namespace LoanService.Api.Models;

public sealed class SimulationRequest
{
    [Range(500_000, 50_000_000)]
    public decimal Amount { get; init; }

    [Required]
    [AllowedValues(3, 6, 12, 24)]
    public int TenorMonths { get; init; }
}

public sealed record SimulationResponse(
    decimal Amount,
    int TenorMonths,
    decimal InterestRatePercent,
    decimal MonthlyInstallment,
    decimal TotalRepayment);
