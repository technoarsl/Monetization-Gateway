
using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Core.Models;
using MonetizationGateway.Infrastructure.Data;

namespace MonetizationGateway.Infrastructure.Repositories;

using MonetizationGateway.Core.Models;

public interface ICustomerRepository
{
    Task<Customer?> GetByApiKeyAsync(string apiKey);
    Task<Tier?> GetTierByCustomerIdAsync(Guid customerId); // ?? ADD THIS
}


public class CustomerRepository : ICustomerRepository
{
    private readonly GatewayDbContext _db;
    public CustomerRepository(GatewayDbContext db) { _db = db; }

    public async Task<Customer?> GetByApiKeyAsync(string apiKey)
    {
        return await _db.Customers.Include(c => c.Tier)
                 .FirstOrDefaultAsync(c => c.ApiKey == apiKey);
    }

    public async Task<Tier?> GetTierByCustomerIdAsync(Guid customerId)
    {
        var customer = await _db.Customers
            .Include(c => c.Tier) // assumes you have navigation property
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);

        if (customer == null)
            return null;

        return await _db.Tiers.FirstOrDefaultAsync(t => t.TierId == customer.TierId);
    }
}
