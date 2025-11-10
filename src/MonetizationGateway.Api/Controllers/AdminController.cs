
using Microsoft.AspNetCore.Mvc;
using MonetizationGateway.Infrastructure.Data;
using MonetizationGateway.Core.Models;

namespace MonetizationGateway.Api.Controllers;

[ApiController]
[Route("admin")]
public class AdminController : ControllerBase
{
    private readonly GatewayDbContext _db;
    public AdminController(GatewayDbContext db) { _db = db; }

    [HttpGet("tiers")]
    public IActionResult GetTiers() => Ok(_db.Tiers.ToList());

    [HttpPost("tiers")]
    public async Task<IActionResult> CreateOrUpdateTier([FromBody] Tier t)
    {
        if (t.TierId == 0) _db.Tiers.Add(t);
        else _db.Tiers.Update(t);
        await _db.SaveChangesAsync();
        return Ok(t);
    }

    [HttpGet("customers/{id}/usage")]
    public IActionResult GetCustomerUsage(Guid id, [FromQuery] int year, [FromQuery] int month)
    {
        var entry = _db.MonthlyUsages.FirstOrDefault(m => m.CustomerId == id && m.Year == year && m.Month == month);
        if (entry == null) return NotFound();
        return Ok(entry);
    }
}
