using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LoanService.Tests;

public sealed class LoanApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;

    public LoanApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "demo-token");
    }

    [Fact]
    public async Task Simulation_WithValidRequest_ReturnsInstallmentAndTotal()
    {
        var response = await _client.PostAsJsonAsync("/loans/simulations", new { amount = 5_000_000, tenorMonths = 12 });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SimulationResult>();
        Assert.NotNull(body);
        Assert.Equal(1.5m, body.InterestRatePercent);
        Assert.Equal(5_900_000m, body.TotalRepayment);
        Assert.Equal(491_666.67m, body.MonthlyInstallment);
    }

    [Fact]
    public async Task Simulation_BelowMinimumAmount_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/loans/simulations", new { amount = 100_000, tenorMonths = 12 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateApplication_WithoutIdempotencyKey_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/loans/applications", ValidApplication());
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateApplication_WithValidRequest_ReturnsAccepted_AndCanBeRetrieved()
    {
        var key = Guid.NewGuid().ToString();
        var request = new HttpRequestMessage(HttpMethod.Post, "/loans/applications") { Content = JsonContent.Create(ValidApplication()) };
        request.Headers.Add("Idempotency-Key", key);
        var createResponse = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Accepted, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ApplicationResult>();
        Assert.NotNull(created);
        Assert.Equal("SUBMITTED", created.Status);

        var getResponse = await _client.GetAsync($"/loans/applications/{created.ApplicationId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task CreateApplication_ReusedIdempotencyKey_ReturnsConflict()
    {
        var key = Guid.NewGuid().ToString();
        var first = new HttpRequestMessage(HttpMethod.Post, "/loans/applications") { Content = JsonContent.Create(ValidApplication()) };
        first.Headers.Add("Idempotency-Key", key);
        Assert.Equal(HttpStatusCode.Accepted, (await _client.SendAsync(first)).StatusCode);

        var second = new HttpRequestMessage(HttpMethod.Post, "/loans/applications") { Content = JsonContent.Create(ValidApplication()) };
        second.Headers.Add("Idempotency-Key", key);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(second)).StatusCode);
    }

    [Fact]
    public async Task CreateApplication_WhenKycIncomplete_ReturnsUnprocessableEntity()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/loans/applications") { Content = JsonContent.Create(ValidApplication()) };
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        request.Headers.Add("X-KYC-Status", "INCOMPLETE");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task DisbursementCallback_ValidResult_UpdatesApplicationStatus()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/loans/applications") { Content = JsonContent.Create(ValidApplication()) };
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var createResponse = await _client.SendAsync(request);
        var created = await createResponse.Content.ReadFromJsonAsync<ApplicationResult>();
        Assert.NotNull(created);

        var callbackResponse = await _client.PostAsJsonAsync("/webhooks/disbursement-result", new
        {
            applicationId = created.ApplicationId,
            status = "DISBURSED",
            disbursedAt = DateTimeOffset.UtcNow
        });
        Assert.Equal(HttpStatusCode.OK, callbackResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/loans/applications/{created.ApplicationId}");
        var updated = await getResponse.Content.ReadFromJsonAsync<ApplicationResult>();
        Assert.NotNull(updated);
        Assert.Equal("DISBURSED", updated.Status);
    }

    [Fact]
    public async Task GetApplication_UnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/loans/applications/UNKNOWN-ID");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Request_WithoutBearerToken_ReturnsUnauthorized()
    {
        using var anonymousClient = _factory.CreateClient();
        var response = await anonymousClient.GetAsync("/loans/applications/UNKNOWN-ID");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static object ValidApplication() => new
    {
        amount = 5_000_000,
        tenorMonths = 12,
        purpose = "EDUCATION",
        disbursementAccount = new { bankCode = "014", accountNumber = "1234567890" }
    };

    private sealed record SimulationResult(decimal InterestRatePercent, decimal MonthlyInstallment, decimal TotalRepayment);
    private sealed record ApplicationResult(string ApplicationId, string Status);
}
