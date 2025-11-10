
using MonetizationGateway.Infrastructure.Repositories;

namespace MonetizationGateway.Worker;

public class MonthlySummaryWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<MonthlySummaryWorker> _logger;

    public MonthlySummaryWorker(IServiceProvider services, ILogger<MonthlySummaryWorker> logger)
    {
        _services = services; _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<IUsageRepository>();
                var now = DateTime.UtcNow;
                await repo.AggregateMonthlyAsync(now.Year, now.Month);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MonthlySummaryWorker");
            }

            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
