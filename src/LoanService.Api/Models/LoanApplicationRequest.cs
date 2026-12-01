using System.ComponentModel.DataAnnotations;

namespace LoanService.Api.Models;

public sealed class LoanApplicationRequest
{
    [Range(500_000, 50_000_000)]
    public decimal Amount { get; init; }

    [Required]
    [AllowedValues(3, 6, 12, 24)]
    public int TenorMonths { get; init; }

    [Required]
    [RegularExpression("^(CONSUMPTIVE|EDUCATION|MEDICAL|BUSINESS)$")]
    public string Purpose { get; init; } = string.Empty;

    public DisbursementAccount? DisbursementAccount { get; init; }
}

public sealed class DisbursementAccount
{
    [Required]
    public string BankCode { get; init; } = string.Empty;

    [Required]
    [MinLength(5)]
    public string AccountNumber { get; init; } = string.Empty;
}
