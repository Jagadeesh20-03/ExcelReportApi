using ExcelReportApi.Models;
using ExcelReportApi.Reports;
using OfficeOpenXml;

namespace ExcelReportApi.Tests;

public class SalesWorkbookBuilderTests
{
    private static readonly SalesRow[] Rows =
    [
        new("SO-000001", new(2026, 1, 5), Region.North, "First customer", "Desk", "Furniture", 2, 100.50m),
        new("SO-000001", new(2026, 1, 5), Region.North, "First customer", "Webcam", "Electronics", 1, 50m),
        new("SO-000002", new(2026, 2, 9), Region.South, "=1+1", "Desk", "Furniture", 3, 100.50m)
    ];

    private static ExcelPackage Build(params SalesRow[] rows)
    {
        var categories = rows.GroupBy(r => r.Category)
            .Select(g => new CategoryTotal(g.Key, g.Sum(r => r.Quantity), g.Sum(r => r.Total))).ToList();
        var summary = new SalesSummary(new(2026, 1, 1), new(2026, 2, 28), null,
            rows.Select(r => r.OrderNumber).Distinct().Count(), rows.Sum(r => r.Quantity), rows.Sum(r => r.Total), categories);
        return new ExcelPackage(new MemoryStream(new SalesWorkbookBuilder().Build(summary, rows)));
    }

    [Fact]
    public void Workbook_has_summary_data_and_pivot_sheets()
    {
        using var package = Build(Rows);
        Assert.Equal(["Summary", "Data", "Pivot"], package.Workbook.Worksheets.Select(s => s.Name));
    }

    [Fact]
    public void Summary_shows_the_totals()
    {
        using var package = Build(Rows);
        var sheet = package.Workbook.Worksheets["Summary"];
        Assert.Equal(2, sheet.Cells["B5"].GetValue<int>());
        Assert.Equal(6, sheet.Cells["B6"].GetValue<int>());
        Assert.Equal(552.50m, sheet.Cells["B7"].GetValue<decimal>());
        Assert.Single(sheet.Drawings);
    }

    [Fact]
    public void Data_sheet_keeps_dates_and_numbers_as_real_values()
    {
        using var package = Build(Rows);
        var sheet = package.Workbook.Worksheets["Data"];
        Assert.Equal(new DateTime(2026, 1, 5), sheet.Cells["B2"].GetValue<DateTime>());
        Assert.Equal("yyyy-mm-dd", sheet.Cells["B2"].Style.Numberformat.Format);
        Assert.Equal(201.00m, sheet.Cells["J2"].GetValue<decimal>());
        Assert.Equal("A1:J4", sheet.Tables["SalesData"].Address.Address);
    }

    [Fact]
    public void Text_that_looks_like_a_formula_stays_text()
    {
        using var package = Build(Rows);
        var cell = package.Workbook.Worksheets["Data"].Cells["E4"];
        Assert.Equal("=1+1", cell.Value);
        Assert.Equal("", cell.Formula);
    }

    [Fact]
    public void Pivot_adds_up_revenue_by_category_and_month()
    {
        using var package = Build(Rows);
        var pivot = package.Workbook.Worksheets["Pivot"].PivotTables["SalesPivot"];
        pivot.Calculate();
        Assert.Equal(552.50, Convert.ToDouble(pivot.GetPivotData("Revenue")), 2);
        Assert.Equal(301.50, Convert.ToDouble(pivot.GetPivotData("Revenue",
            [new("Category", "Furniture"), new("Month", "2026-02")])), 2);
    }

    [Fact]
    public void Pivot_leaves_room_for_the_region_filter_below_the_title()
    {
        using var package = Build(Rows);
        var sheet = package.Workbook.Worksheets["Pivot"];
        var pivot = sheet.PivotTables["SalesPivot"];

        // Excel puts the filter two rows above the pivot. If anything is there, it shows #SPILL! instead of numbers.
        Assert.Equal("Region", Assert.Single(pivot.PageFields).Name);
        var filterRow = pivot.Address.Start.Row - 2;
        Assert.True(filterRow > 1, "The filter would cover the title in row 1.");
        Assert.All(sheet.Cells[filterRow, 1, filterRow + 1, 10], cell => Assert.Null(cell.Value));
    }

    [Fact]
    public void Empty_report_is_still_a_valid_workbook_without_a_pivot()
    {
        using var package = Build();
        Assert.Equal(["Summary", "Data"], package.Workbook.Worksheets.Select(s => s.Name));
        Assert.Equal(0m, package.Workbook.Worksheets["Summary"].Cells["B7"].GetValue<decimal>());
    }
}
