using MonetizationGateway.Core.Models;
using MonetizationGateway.Infrastructure.Repositories;

namespace MonetizationGateway.Api.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IServiceScopeFactory _scopeFactory;

    public RequestLoggingMiddleware(RequestDelegate next, IServiceScopeFactory scopeFactory)
    {
        _next = next;
        _scopeFactory = scopeFactory;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            // Always create a scope for the repository
            using var scope = _scopeFactory.CreateScope();
            var usageRepo = scope.ServiceProvider.GetRequiredService<IUsageRepository>();

            // Try to get CustomerId if available
            Guid? customerId = null;
            if (context.Items.TryGetValue("CustomerId", out var cidObj) && cidObj is Guid cid)
            {
                customerId = cid;
            }

            // Build the log entry
            var log = new ApiCallLog
            {
                CustomerId = customerId,
                Endpoint = context.Request.Path,
                HttpMethod = context.Request.Method,
                TimestampUtc = DateTime.UtcNow,
                ResponseStatus = context.Response.StatusCode,
                PayloadSummary = $"DurationMs={stopwatch.ElapsedMilliseconds}"
            };

            // Log the call (even if unauthorized or rate-limited)
            try
            {
                await usageRepo.LogAsync(log);
            }
            catch (Exception ex)
            {
                // Log failure to console, but do not crash the pipeline
                Console.WriteLine($"[RequestLoggingMiddleware] Failed to log request: {ex.Message}");
            }
        }
    }
}
