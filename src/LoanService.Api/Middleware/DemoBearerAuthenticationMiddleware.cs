using System.Net;
using System.Text.Json;

namespace LoanService.Api.Middleware;

/// <summary>
/// Demo authentication for this assessment. Replace with JWT validation in production.
/// Accepted sandbox token: demo-token.
/// </summary>
public sealed class DemoBearerAuthenticationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path == "/" || context.Request.Path.StartsWithSegments("/openapi"))
        {
            await next(context);
            return;
        }

        var authorization = context.Request.Headers.Authorization.ToString();
        if (!string.Equals(authorization, "Bearer demo-token", StringComparison.Ordinal))
        {
            context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                code = "UNAUTHORIZED",
                message = "Bearer token tidak valid atau tidak tersedia.",
                traceId = context.TraceIdentifier
            }));
            return;
        }

        await next(context);
    }
}
