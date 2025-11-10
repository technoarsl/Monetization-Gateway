
namespace MonetizationGateway.Core.Models;

public class Customer
{
    public Guid CustomerId { get; set; }
    public string Name { get; set; } = null!;
    public string ApiKey { get; set; } = null!;
    public int TierId { get; set; }
    public Tier? Tier { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
