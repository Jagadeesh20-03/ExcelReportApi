using System.Globalization;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
using OfficeOpenXml.Table;
using OfficeOpenXml.Table.PivotTable;

namespace ExcelReportApi.Reports;

/// <summary>Turns report rows into a workbook with three sheets: Summary, Data and Pivot.</summary>
public class SalesWorkbookBuilder
{
    private const string Money = "#,##0.00";
    private static readonly string[] Headers =
        ["Order", "Date", "Month", "Region", "Customer", "Product", "Category", "Quantity", "Unit price", "Total"];

    // EPPlus is free for personal, noncommercial projects like this one. Commercial use needs a paid licence.
    static SalesWorkbookBuilder() => ExcelPackage.License.SetNonCommercialPersonal("S V Jagadeesh Mouli Jyothula");

    public byte[] Build(SalesSummary summary, IReadOnlyList<SalesRow> rows)
    {
        using var package = new ExcelPackage();
        AddSummary(package, summary);
        var data = AddData(package, rows);
        if (rows.Count > 0) AddPivot(package, data); // a pivot table needs at least one row
        return package.GetAsByteArray();
    }

    private static void AddSummary(ExcelPackage package, SalesSummary summary)
    {
        var sheet = package.Workbook.Worksheets.Add("Summary");
        sheet.Cells["A1"].Value = "Sales report";
        sheet.Cells["A1"].Style.Font.Size = 16;
        sheet.Cells["A1"].Style.Font.Bold = true;

        (string Label, object Value, string? Format)[] facts =
        [
            ("Period", $"{summary.From:yyyy-MM-dd} to {summary.To:yyyy-MM-dd}", null),
            ("Region", summary.Region?.ToString() ?? "All", null),
            ("Orders", summary.Orders, "#,##0"),
            ("Units sold", summary.UnitsSold, "#,##0"),
            ("Revenue", summary.Revenue, Money)
        ];
        for (var i = 0; i < facts.Length; i++)
        {
            sheet.Cells[i + 3, 1].Value = facts[i].Label;
            sheet.Cells[i + 3, 2].Value = facts[i].Value;
            sheet.Cells[i + 3, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
            if (facts[i].Format is { } format) sheet.Cells[i + 3, 2].Style.Numberformat.Format = format;
        }

        const int headerRow = 10;
        sheet.Cells[headerRow, 1].Value = "Category";
        sheet.Cells[headerRow, 2].Value = "Units";
        sheet.Cells[headerRow, 3].Value = "Revenue";
        sheet.Cells[headerRow, 1, headerRow, 3].Style.Font.Bold = true;
        sheet.Cells[headerRow, 2, headerRow, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

        var row = headerRow;
        foreach (var category in summary.Categories)
        {
            row++;
            sheet.Cells[row, 1].Value = category.Category;
            sheet.Cells[row, 2].Value = category.Quantity;
            sheet.Cells[row, 3].Value = category.Revenue;
            sheet.Cells[row, 3].Style.Numberformat.Format = Money;
        }

        if (row > headerRow)
        {
            var chart = sheet.Drawings.AddBarChart("RevenueByCategory", eBarChartType.ColumnClustered);
            chart.Title.Text = "Revenue by category";
            chart.Series.Add(sheet.Cells[headerRow + 1, 3, row, 3], sheet.Cells[headerRow + 1, 1, row, 1]);
            chart.Legend.Remove();
            chart.SetPosition(1, 0, 4, 0);
            chart.SetSize(520, 320);
        }

        sheet.Columns[1, 3].Width = 24;
    }

    private static ExcelTable AddData(ExcelPackage package, IReadOnlyList<SalesRow> rows)
    {
        var sheet = package.Workbook.Worksheets.Add("Data");
        for (var c = 0; c < Headers.Length; c++) sheet.Cells[1, c + 1].Value = Headers[c];

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            // Text is stored as a value, so a customer called "=1+1" stays text and never becomes a formula.
            object[] values =
            [
                row.OrderNumber, row.OrderDate.ToDateTime(TimeOnly.MinValue),
                row.OrderDate.ToString("yyyy-MM", CultureInfo.InvariantCulture), row.Region.ToString(),
                row.CustomerName, row.Product, row.Category, row.Quantity, row.UnitPrice, row.Total
            ];
            for (var c = 0; c < values.Length; c++) sheet.Cells[i + 2, c + 1].Value = values[c];
        }

        var table = sheet.Tables.Add(sheet.Cells[1, 1, Math.Max(rows.Count + 1, 2), Headers.Length], "SalesData");
        table.TableStyle = TableStyles.Medium2;

        sheet.Columns[1, Headers.Length].Width = 16;
        sheet.Columns[5, 6].Width = 24;
        sheet.Columns[2].Style.Numberformat.Format = "yyyy-mm-dd";
        sheet.Columns[9, 10].Style.Numberformat.Format = Money;
        sheet.View.FreezePanes(2, 1);
        return table;
    }

    // Excel works out the pivot numbers itself when it opens the file.
    private static void AddPivot(ExcelPackage package, ExcelTable data)
    {
        var sheet = package.Workbook.Worksheets.Add("Pivot");
        sheet.Cells["A1"].Value = "Revenue by category and month";
        sheet.Cells["A1"].Style.Font.Bold = true;

        // The Region filter is placed two rows above the pivot, so row 3 must stay free.
        var pivot = sheet.PivotTables.Add(sheet.Cells["A5"], data, "SalesPivot");
        pivot.RowFields.Add(pivot.Fields["Category"]);
        pivot.RowFields.Add(pivot.Fields["Product"]);
        var month = pivot.ColumnFields.Add(pivot.Fields["Month"]);
        month.Sort = eSortType.Ascending;
        pivot.PageFields.Add(pivot.Fields["Region"]);

        var revenue = pivot.DataFields.Add(pivot.Fields["Total"]);
        revenue.Name = "Revenue";
        revenue.Function = DataFieldFunctions.Sum;
        revenue.Format = Money;
    }
}
