using System.Collections.Concurrent;
using LoanService.Api.Models;

namespace LoanService.Api.Services;

public sealed class LoanServiceManager : ILoanService
{
    private const decimal MonthlyInterestRate = 1.5m;
    private readonly ConcurrentDictionary<string, LoanApplication> _applications = new();
    private readonly ConcurrentDictionary<string, string> _idempotencyKeys = new();
    private readonly object _createLock = new();

    public SimulationResponse Simulate(SimulationRequest request)
    {
        var total = request.Amount * (1 + (MonthlyInterestRate / 100 * request.TenorMonths));
        var installment = Math.Round(total / request.TenorMonths, 2, MidpointRounding.AwayFromZero);
        return new SimulationResponse(request.Amount, request.TenorMonths, MonthlyInterestRate, installment, Math.Round(total, 2));
    }

    public (LoanApplication? Application, string? ErrorCode, string? ErrorMessage) Create(
        LoanApplicationRequest request, string idempotencyKey, bool kycComplete)
    {
        lock (_createLock)
        {
            if (_idempotencyKeys.TryGetValue(idempotencyKey, out var existingId))
                return (null, "IDEMPOTENCY_KEY_REUSED", $"Idempotency-Key sudah digunakan untuk pengajuan {existingId}.");

            if (!kycComplete)
                return (null, "KYC_INCOMPLETE", "KYC belum lengkap. Lengkapi verifikasi identitas sebelum mengajukan pinjaman.");

            var now = DateTimeOffset.UtcNow;
            var id = $"LN-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            var application = new LoanApplication
            {
                ApplicationId = id,
                Status = "SUBMITTED",
                Amount = request.Amount,
                TenorMonths = request.TenorMonths,
                CreatedAt = now,
                UpdatedAt = now
            };

            _applications[id] = application;
            _idempotencyKeys[idempotencyKey] = id;
            return (application, null, null);
        }
    }

    public LoanApplication? Get(string applicationId) =>
        _applications.TryGetValue(applicationId, out var application) ? application : null;

    public bool ApplyDisbursementResult(DisbursementResultRequest request)
    {
        if (!_applications.TryGetValue(request.ApplicationId, out var application)) return false;
        if (request.Status is not ("DISBURSED" or "FAILED")) return false;

        application.Status = request.Status;
        application.UpdatedAt = request.DisbursedAt ?? DateTimeOffset.UtcNow;
        return true;
    }
}
