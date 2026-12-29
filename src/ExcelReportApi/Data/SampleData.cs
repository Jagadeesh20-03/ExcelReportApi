using ExcelReportApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ExcelReportApi.Data;

/// <summary>Made-up data for trying the API. The fixed random seed gives the same data every time.</summary>
public static class SampleData
{
    public const int OrderCount = 240;

    public static async Task SeedAsync(SalesDbContext db, CancellationToken ct = default)
    {
        if (await db.Products.AnyAsync(ct)) return;

        Product[] products =
        [
            new() { Name = "Office chair", Category = "Furniture", UnitPrice = 7499.00m },
            new() { Name = "Standing desk", Category = "Furniture", UnitPrice = 18999.00m },
            new() { Name = "Bookshelf", Category = "Furniture", UnitPrice = 5250.00m },
            new() { Name = "Monitor 27 inch", Category = "Electronics", UnitPrice = 16490.00m },
            new() { Name = "Wireless keyboard", Category = "Electronics", UnitPrice = 2199.50m },
            new() { Name = "Webcam", Category = "Electronics", UnitPrice = 3299.00m },
            new() { Name = "Notebook pack", Category = "Stationery", UnitPrice = 349.75m },
            new() { Name = "Printer paper", Category = "Stationery", UnitPrice = 289.00m }
        ];
        db.Products.AddRange(products);

        var random = new Random(2026);
        var regions = Enum.GetValues<Region>();
        var firstDay = new DateOnly(2026, 1, 1);

        for (var i = 0; i < OrderCount; i++)
        {
            var order = new Order
            {
                OrderDate = firstDay.AddDays(random.Next(180)),
                Region = regions[random.Next(regions.Length)],
                CustomerName = $"Sample Customer {random.Next(1, 31):D2}"
            };
            foreach (var product in random.GetItems(products, random.Next(1, 4)).Distinct())
                order.Lines.Add(new OrderLine { Product = product, Quantity = random.Next(1, 11), UnitPrice = product.UnitPrice });
            db.Orders.Add(order);
        }

        await db.SaveChangesAsync(ct);
    }
}
