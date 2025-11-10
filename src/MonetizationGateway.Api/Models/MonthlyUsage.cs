
namespace MonetizationGateway.Core.Models;

public class MonthlyUsage
{
    public long MonthlyUsageId { get; set; }
    public Guid CustomerId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public long RequestCount { get; set; }
    public decimal PriceCharged { get; set; }
    public DateTime LastComputedAt { get; set; }
}
