using ExcelReportApi.Data;
using ExcelReportApi.Models;
using ExcelReportApi.Orders;
using Microsoft.EntityFrameworkCore;

namespace ExcelReportApi.Reports;

public class SalesReportService(SalesDbContext db)
{
    /// <summary>The workbook is built in memory, so very large exports are refused instead of slowing the server.</summary>
    public const int MaxRows = 50_000;

    public async Task<SalesSummary> GetSummaryAsync(SalesReportFilter filter, CancellationToken ct)
    {
        var lines = Filter(filter);

        // SQL Server does the adding up; only one row per category comes back.
        var categories = await lines
            .GroupBy(l => l.Product!.Category)
            .Select(g => new CategoryTotal(g.Key, g.Sum(l => l.Quantity), g.Sum(l => l.Quantity * l.UnitPrice)))
            .ToListAsync(ct);
        var orders = await lines.Select(l => l.OrderId).Distinct().CountAsync(ct);

        return new SalesSummary(filter.From!.Value, filter.To!.Value, filter.Region, orders,
            categories.Sum(c => c.Quantity), categories.Sum(c => c.Revenue),
            categories.OrderByDescending(c => c.Revenue).ToList());
    }

    public async Task<IReadOnlyList<SalesRow>> GetRowsAsync(SalesReportFilter filter, CancellationToken ct)
    {
        var rows = await Filter(filter)
            .OrderBy(l => l.Order!.OrderDate).ThenBy(l => l.OrderId).ThenBy(l => l.Id)
            .Take(MaxRows + 1)
            .Select(l => new SalesRow(Order.FormatNumber(l.OrderId), l.Order!.OrderDate, l.Order.Region,
                l.Order.CustomerName, l.Product!.Name, l.Product.Category, l.Quantity, l.UnitPrice))
            .ToListAsync(ct);

        return rows.Count <= MaxRows
            ? rows
            : throw new BusinessRuleException($"The report has more than {MaxRows:N0} rows. Choose a shorter period or one region.");
    }

    private IQueryable<OrderLine> Filter(SalesReportFilter filter)
    {
        var lines = db.OrderLines.AsNoTracking()
            .Where(l => l.Order!.OrderDate >= filter.From && l.Order.OrderDate <= filter.To);
        return filter.Region is { } region ? lines.Where(l => l.Order!.Region == region) : lines;
    }
}
