using LoanService.Api.Middleware;
using LoanService.Api.Models;
using LoanService.Api.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(new ApiError(
        "VALIDATION_ERROR",
        "Request tidak valid. Periksa kembali field yang dikirim.",
        context.HttpContext.TraceIdentifier));
});
builder.Services.AddSingleton<ILoanService, LoanServiceManager>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<DemoBearerAuthenticationMiddleware>();
app.MapOpenApi();
app.MapControllers();
app.MapGet("/", () => Results.Ok(new
{
    service = "Loan Service API - PT. XYZ",
    version = "1.0.0",
    status = "running",
    documentation = "/openapi/v1.json"
}));

app.Run();

// Required by integration tests.
public partial class Program { }
