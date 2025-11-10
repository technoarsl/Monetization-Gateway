
using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Core.Models;
using MonetizationGateway.Infrastructure.Data;

namespace MonetizationGateway.Infrastructure.Repositories;

public interface IUsageRepository
{
    Task LogAsync(ApiCallLog log);
    Task AggregateMonthlyAsync(int year, int month);
}

public class UsageRepository : IUsageRepository
{
    private readonly GatewayDbContext _db;
    public UsageRepository(GatewayDbContext db) { _db = db; }

    public async Task LogAsync(ApiCallLog log)
    {
        _db.ApiCallLogs.Add(log);
        await _db.SaveChangesAsync();
    }

    public async Task AggregateMonthlyAsync(int year, int month)
    {
        var grouped = await _db.ApiCallLogs
            .Where(l => l.TimestampUtc.Year == year && l.TimestampUtc.Month == month)
            .GroupBy(l => l.CustomerId)
            .Select(g => new { CustomerId = g.Key, Count = g.LongCount() })
            .ToListAsync();

        foreach (var g in grouped)
        {
            var customer = await _db.Customers.Include(c => c.Tier).FirstOrDefaultAsync(c => c.CustomerId == g.CustomerId);
            if (customer == null) continue;

            var existing = await _db.MonthlyUsages.FirstOrDefaultAsync(m => m.CustomerId == g.CustomerId && m.Year == year && m.Month == month);
            if (existing == null)
            {
                _db.MonthlyUsages.Add(new MonthlyUsage
                {
                    CustomerId = g.CustomerId.Value,
                    Year = year,
                    Month = month,
                    RequestCount = g.Count,
                    PriceCharged = customer.Tier?.PricePerMonth ?? 0m,
                    LastComputedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.RequestCount = g.Count;
                existing.PriceCharged = customer.Tier?.PricePerMonth ?? 0m;
                existing.LastComputedAt = DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync();
    }
}
