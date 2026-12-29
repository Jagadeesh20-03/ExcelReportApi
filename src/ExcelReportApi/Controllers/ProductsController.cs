using ExcelReportApi.Data;
using ExcelReportApi.Orders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExcelReportApi.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(SalesDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<ProductResponse>> GetAll(CancellationToken ct) =>
        await db.Products.AsNoTracking()
            .OrderBy(p => p.Category).ThenBy(p => p.Name)
            .Select(p => new ProductResponse(p.Id, p.Name, p.Category, p.UnitPrice))
            .ToListAsync(ct);
}
