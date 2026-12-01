using Microsoft.AspNetCore.Mvc;
using LoanService.Api.Models;
using LoanService.Api.Services;

namespace LoanService.Api.Controllers;

[ApiController]
[Route("loans")]
public sealed class LoansController(ILoanService loanService) : ControllerBase
{
    [HttpPost("simulations")]
    [ProducesResponseType<SimulationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    public IActionResult Simulate([FromBody] SimulationRequest request)
    {
        if (!ModelState.IsValid) return ValidationError();
        return Ok(loanService.Simulate(request));
    }

    [HttpPost("applications")]
    [ProducesResponseType<LoanApplication>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiError>(StatusCodes.Status422UnprocessableEntity)]
    public IActionResult Create([FromBody] LoanApplicationRequest request)
    {
        if (!ModelState.IsValid) return ValidationError();

        var key = Request.Headers["Idempotency-Key"].ToString();
        if (!Guid.TryParse(key, out _))
            return BadRequest(new ApiError("INVALID_IDEMPOTENCY_KEY", "Header Idempotency-Key wajib berisi UUID yang valid.", HttpContext.TraceIdentifier));

        var kycComplete = !string.Equals(Request.Headers["X-KYC-Status"].ToString(), "INCOMPLETE", StringComparison.OrdinalIgnoreCase);
        var result = loanService.Create(request, key, kycComplete);
        if (result.ErrorCode == "IDEMPOTENCY_KEY_REUSED")
            return Conflict(new ApiError(result.ErrorCode, result.ErrorMessage!, HttpContext.TraceIdentifier));
        if (result.ErrorCode == "KYC_INCOMPLETE")
            return UnprocessableEntity(new ApiError(result.ErrorCode, result.ErrorMessage!, HttpContext.TraceIdentifier));

        return Accepted($"/loans/applications/{result.Application!.ApplicationId}", result.Application);
    }

    [HttpGet("applications/{applicationId}")]
    [ProducesResponseType<LoanApplication>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public IActionResult Get(string applicationId)
    {
        var application = loanService.Get(applicationId);
        return application is null
            ? NotFound(new ApiError("APPLICATION_NOT_FOUND", "Pengajuan tidak ditemukan.", HttpContext.TraceIdentifier))
            : Ok(application);
    }

    private BadRequestObjectResult ValidationError() =>
        BadRequest(new ApiError("VALIDATION_ERROR", "Request tidak valid. Periksa kembali field yang dikirim.", HttpContext.TraceIdentifier));
}
