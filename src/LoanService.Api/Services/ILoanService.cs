using LoanService.Api.Models;

namespace LoanService.Api.Services;

public interface ILoanService
{
    SimulationResponse Simulate(SimulationRequest request);
    (LoanApplication? Application, string? ErrorCode, string? ErrorMessage) Create(LoanApplicationRequest request, string idempotencyKey, bool kycComplete);
    LoanApplication? Get(string applicationId);
    bool ApplyDisbursementResult(DisbursementResultRequest request);
}
