using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Infrastructure.Repositories;
using MonetizationGateway.Infrastructure.Redis;
using StackExchange.Redis;
using MonetizationGateway.Core.Models;

namespace MonetizationGateway.Api.Middleware
{
    public class RateAndQuotaMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConnectionMultiplexer _redis;

        public RateAndQuotaMiddleware(RequestDelegate next, IServiceScopeFactory scopeFactory, IConnectionMultiplexer redis)
        {
            _next = next;
            _scopeFactory = scopeFactory;
            _redis = redis;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            string apiKey = context.Request.Headers["x-api-key"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("Missing API key");
                await LogRequestAsync(context, null, 401, "Missing API key");
                return;
            }

            using var scope = _scopeFactory.CreateScope();
            var customerRepo = scope.ServiceProvider.GetRequiredService<ICustomerRepository>();
            var usageRepo = scope.ServiceProvider.GetRequiredService<IUsageRepository>();

            var customer = await customerRepo.GetByApiKeyAsync(apiKey);
            if (customer == null)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("Invalid API key");
                await LogRequestAsync(context, null, 401, "Invalid API key");
                return;
            }

            var tier = await customerRepo.GetTierByCustomerIdAsync(customer.CustomerId);
            if (tier == null)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Tier not found");
                await LogRequestAsync(context, customer.CustomerId, 403, "Tier not found");
                return;
            }

            var db = _redis.GetDatabase();

            // 1?? Check monthly quota
            string monthlyKey = $"usage:{customer.CustomerId}:{DateTime.UtcNow:yyyyMM}";
            int monthlyUsage = (int)(await db.StringGetAsync(monthlyKey));

            if (monthlyUsage >= tier.MonthlyQuota)
            {
                context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
                await context.Response.WriteAsync("Monthly quota exceeded");
                await LogRequestAsync(context, customer.CustomerId, 402, "Monthly quota exceeded");
                return;
            }

            // 2?? Rate limiting per second
            string rateKey = $"rate:{customer.CustomerId}:{DateTime.UtcNow:yyyyMMddHHmmss}";
            long rateCount = await db.StringIncrementAsync(rateKey);
            await db.KeyExpireAsync(rateKey, TimeSpan.FromSeconds(1));

            if (rateCount > tier.RateLimitPerSecond)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.Response.Headers["retry-after"] = "1";
                await context.Response.WriteAsync("Rate limit exceeded");
                await LogRequestAsync(context, customer.CustomerId, 429, "Rate limit exceeded");
                return;
            }

            // Continue through pipeline
            await _next(context);

            // 3?? Log successful (200) calls & increment monthly usage
            if (context.Response.StatusCode == 200)
            {
                await db.StringIncrementAsync(monthlyKey);
                await db.KeyExpireAsync(monthlyKey, TimeSpan.FromDays(31));
            }

            await LogRequestAsync(context, customer.CustomerId, context.Response.StatusCode, $"DurationMs={0}");
        }

        private async Task LogRequestAsync(HttpContext context, Guid? customerId, int statusCode, string summary)
        {
            using var scope = _scopeFactory.CreateScope();
            var usageRepo = scope.ServiceProvider.GetRequiredService<IUsageRepository>();

            var log = new ApiCallLog
            {
                CustomerId = customerId,
                Endpoint = context.Request.Path,
                HttpMethod = context.Request.Method,
                TimestampUtc = DateTime.UtcNow,
                ResponseStatus = statusCode,
                PayloadSummary = summary
            };

            await usageRepo.LogAsync(log);
        }
    }
}
