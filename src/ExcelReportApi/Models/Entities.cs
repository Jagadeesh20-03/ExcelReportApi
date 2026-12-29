namespace ExcelReportApi.Models;

public enum Region { North, South, East, West }

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Category { get; set; }
    public decimal UnitPrice { get; set; }
}

public class Order
{
    public int Id { get; set; }
    public DateOnly OrderDate { get; set; }
    public Region Region { get; set; }
    public required string CustomerName { get; set; }
    public List<OrderLine> Lines { get; set; } = [];

    public static string FormatNumber(int id) => $"SO-{id:D6}";
}

public class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }

    /// <summary>Copied from the product when the order is placed, so later price changes don't rewrite old reports.</summary>
    public decimal UnitPrice { get; set; }
}
