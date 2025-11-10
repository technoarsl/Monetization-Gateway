using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Infrastructure.Data;
using MonetizationGateway.Infrastructure.Repositories;
using MonetizationGateway.Api.Middleware;
using MonetizationGateway.Infrastructure.Redis;
using StackExchange.Redis;
using MonetizationGateway.Worker;
using Microsoft.OpenApi.Models;
using MonetizationGateway.Core.Models;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// ? Updated Swagger configuration with API Key support
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "MonetizationGateway.Api",
        Version = "v1",
        Description = "Monetization Gateway API with Rate Limiting and Quota Management"
    });

    // Add API key definition
    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "Enter your API key below:",
        Name = "x-api-key", // Header name
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "ApiKeyScheme"
    });

    // Add security requirement (applies globally)
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                },
                Scheme = "ApiKeyScheme",
                Name = "x-api-key",
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    });
});

// DbContext
builder.Services.AddDbContext<GatewayDbContext>(opts =>
    opts.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Redis
var redisConf = builder.Configuration.GetValue<string>("Redis:Configuration") ?? "localhost:6379";
RedisConnectionFactory.Initialize(redisConf);
builder.Services.AddSingleton<IConnectionMultiplexer>(sp => RedisConnectionFactory.Connection);

// Repositories
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IUsageRepository, UsageRepository>();

// Hosted Worker
builder.Services.AddHostedService<MonthlySummaryWorker>();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var db = services.GetRequiredService<GatewayDbContext>();

    // Retry loop - waits for SQL Server to be available
    var retries = 10;
    var delay = TimeSpan.FromSeconds(5);

    for (int i = 0; ; i++)
    {
        try
        {
            db.Database.Migrate();
            // Seed if empty
            if (!db.Tiers.Any())
            {
                db.Tiers.AddRange(
                    new Tier { Name = "Free", MonthlyQuota = 5, RateLimitPerSecond = 2, PricePerMonth = 0m, IsActive = true },
                    new Tier { Name = "Pro", MonthlyQuota = 100000, RateLimitPerSecond = 10, PricePerMonth = 50m, IsActive = true }
                );
                db.SaveChanges();
            }

            if (!db.Customers.Any())
            {
                db.Customers.Add(new Customer
                {
                    CustomerId = Guid.Parse("3BCAD916-CBE0-4960-8099-C1C64AA5D856"),
                    Name = "Free Plan User",
                    ApiKey = "test-api-key",
                    TierId = db.Tiers.First(t => t.Name == "Free").TierId,
                    CreatedAt = DateTime.UtcNow
                });

                db.Customers.Add(new Customer
                {
                    CustomerId = Guid.Parse("A1C97B21-9A67-4C6C-9A43-B4A0CDBD3E72"),
                    Name = "Pro Plan User",
                    ApiKey = "pro-api-key",
                    TierId = db.Tiers.First(t => t.Name == "Pro").TierId,
                    CreatedAt = DateTime.UtcNow
                });

                db.SaveChanges();
            }

            break; // success
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Waiting for database to be ready... attempt {Attempt}", i + 1);
            if (i >= retries) throw; // rethrow if exhausted
            await Task.Delay(delay);
        }
    }
}
// Swagger + Development settings
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "MonetizationGateway.Api v1");
        c.RoutePrefix = string.Empty; // Swagger at root URL (optional)
    });
}

app.UseHttpsRedirection();

app.UseMiddleware<RateAndQuotaMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

app.MapControllers();

app.Run();
