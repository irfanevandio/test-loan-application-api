using Microsoft.AspNetCore.Mvc;
using LoanService.Api.Models;
using LoanService.Api.Services;

namespace LoanService.Api.Controllers;

[ApiController]
[Route("webhooks")]
public sealed class WebhooksController(ILoanService loanService) : ControllerBase
{
    [HttpPost("disbursement-result")]
    public IActionResult DisbursementResult([FromBody] DisbursementResultRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ApplicationId) || string.IsNullOrWhiteSpace(request.Status))
            return BadRequest(new ApiError("VALIDATION_ERROR", "applicationId dan status wajib diisi.", HttpContext.TraceIdentifier));

        if (request.Status is not ("DISBURSED" or "FAILED"))
            return BadRequest(new ApiError("INVALID_STATUS", "Status hanya boleh DISBURSED atau FAILED.", HttpContext.TraceIdentifier));

        if (!loanService.ApplyDisbursementResult(request))
            return NotFound(new ApiError("APPLICATION_NOT_FOUND", "Pengajuan tidak ditemukan atau callback tidak valid.", HttpContext.TraceIdentifier));

        return Ok(new { message = "Callback pencairan berhasil diproses." });
    }
}
