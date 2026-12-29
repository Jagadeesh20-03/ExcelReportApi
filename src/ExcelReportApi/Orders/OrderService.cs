using ExcelReportApi.Data;
using ExcelReportApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ExcelReportApi.Orders;

/// <summary>Raised when a request is well formed but breaks a business rule. Returned to the client as 422.</summary>
public class BusinessRuleException(string message) : Exception(message);

public class OrderService(SalesDbContext db, TimeProvider clock)
{
    public async Task<OrderResponse?> FindAsync(int id, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .SingleOrDefaultAsync(o => o.Id == id, ct);
        return order is null ? null : ToResponse(order);
    }

    public async Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        if (request.OrderDate > today)
            throw new BusinessRuleException("The order date can't be in the future.");

        var productIds = request.Lines.Select(l => l.ProductId).ToList();
        if (productIds.Distinct().Count() != productIds.Count)
            throw new BusinessRuleException("Each product can appear only once in an order.");

        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var unknown = productIds.Where(id => !products.ContainsKey(id)).ToList();
        if (unknown.Count > 0)
            throw new BusinessRuleException($"Unknown product id: {string.Join(", ", unknown)}.");

        var order = new Order
        {
            OrderDate = request.OrderDate!.Value,
            Region = request.Region!.Value,
            CustomerName = request.CustomerName.Trim(),
            Lines = request.Lines.Select(l => new OrderLine
            {
                Product = products[l.ProductId],
                Quantity = l.Quantity,
                UnitPrice = products[l.ProductId].UnitPrice // the price comes from the database, never from the client
            }).ToList()
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return ToResponse(order);
    }

    private static OrderResponse ToResponse(Order order)
    {
        var lines = order.Lines
            .Select(l => new OrderLineResponse(l.Product!.Name, l.Quantity, l.UnitPrice, l.Quantity * l.UnitPrice))
            .ToList();
        return new OrderResponse(order.Id, Order.FormatNumber(order.Id), order.OrderDate, order.Region,
            order.CustomerName, lines, lines.Sum(l => l.Total));
    }
}
