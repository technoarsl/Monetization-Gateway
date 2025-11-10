
using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Core.Models;

namespace MonetizationGateway.Infrastructure.Data;

public class GatewayDbContext : DbContext
{
    public GatewayDbContext(DbContextOptions<GatewayDbContext> opts) : base(opts) { }

    public DbSet<Tier> Tiers { get; set; } = null!;
    public DbSet<Customer> Customers { get; set; } = null!;
    public DbSet<ApiCallLog> ApiCallLogs { get; set; } = null!;
    public DbSet<MonthlyUsage> MonthlyUsages { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tier>().ToTable("Tier").HasKey(t => t.TierId);
        modelBuilder.Entity<Customer>().ToTable("Customer").HasKey(c => c.CustomerId);
        modelBuilder.Entity<ApiCallLog>().ToTable("ApiCallLog").HasKey(l => l.LogId);
        modelBuilder.Entity<MonthlyUsage>().ToTable("MonthlyUsage").HasKey(m => m.MonthlyUsageId);

        base.OnModelCreating(modelBuilder);
    }

}
