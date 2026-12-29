using System.ComponentModel.DataAnnotations;
using ExcelReportApi.Models;

namespace ExcelReportApi.Orders;

public record ProductResponse(int Id, string Name, string Category, decimal UnitPrice);

public record OrderLineResponse(string Product, int Quantity, decimal UnitPrice, decimal Total);

public record OrderResponse(
    int Id, string Number, DateOnly OrderDate, Region Region, string CustomerName,
    IReadOnlyList<OrderLineResponse> Lines, decimal Total);

public record CreateOrderLine
{
    [Range(1, int.MaxValue)] public int ProductId { get; init; }
    [Range(1, 10_000)] public int Quantity { get; init; }
}

public record CreateOrderRequest
{
    [Required] public DateOnly? OrderDate { get; init; }
    [Required, EnumDataType(typeof(Region))] public Region? Region { get; init; }
    [Required, StringLength(150, MinimumLength = 2)] public string CustomerName { get; init; } = "";
    [Required, MinLength(1), MaxLength(100)] public IReadOnlyList<CreateOrderLine> Lines { get; init; } = [];
}
