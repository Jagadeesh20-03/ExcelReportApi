using System.ComponentModel.DataAnnotations;
using ExcelReportApi.Models;

namespace ExcelReportApi.Reports;

public class SalesReportFilter : IValidatableObject
{
    public const int MaxDays = 366;

    [Required] public DateOnly? From { get; set; }
    [Required] public DateOnly? To { get; set; }
    [EnumDataType(typeof(Region))] public Region? Region { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
            yield return new ValidationResult("'from' must be on or before 'to'.", [nameof(From)]);
        else if (To?.DayNumber - From?.DayNumber >= MaxDays)
            yield return new ValidationResult($"The period can't be longer than {MaxDays} days.", [nameof(To)]);
    }
}

/// <summary>One order line, flattened for the Data sheet.</summary>
public record SalesRow(
    string OrderNumber, DateOnly OrderDate, Region Region, string CustomerName,
    string Product, string Category, int Quantity, decimal UnitPrice)
{
    public decimal Total => Quantity * UnitPrice;
}

public record CategoryTotal(string Category, int Quantity, decimal Revenue);

public record SalesSummary(
    DateOnly From, DateOnly To, Region? Region,
    int Orders, int UnitsSold, decimal Revenue, IReadOnlyList<CategoryTotal> Categories);
