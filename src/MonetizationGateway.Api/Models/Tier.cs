
namespace MonetizationGateway.Core.Models;

public class Tier
{
    public int TierId { get; set; }
    public string Name { get; set; } = null!;
    public long MonthlyQuota { get; set; }
    public int RateLimitPerSecond { get; set; }
    public decimal PricePerMonth { get; set; }
    public bool IsActive { get; set; } = true;
}
