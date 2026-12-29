using ExcelReportApi.Reports;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExcelReportApi.Controllers;

[ApiController]
[Route("api/reports/sales")]
public class SalesReportsController(SalesReportService reports, SalesWorkbookBuilder workbooks) : ControllerBase
{
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Totals for a period, as JSON.</summary>
    [HttpGet]
    public Task<SalesSummary> GetSummary([FromQuery] SalesReportFilter filter, CancellationToken ct) =>
        reports.GetSummaryAsync(filter, ct);

    /// <summary>The same period as an Excel file with Summary, Data and Pivot sheets.</summary>
    [HttpGet("excel"), EnableRateLimiting("excel")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<FileContentResult> GetExcel([FromQuery] SalesReportFilter filter, CancellationToken ct)
    {
        var rows = await reports.GetRowsAsync(filter, ct);
        var summary = await reports.GetSummaryAsync(filter, ct);
        var name = $"sales-{filter.From:yyyyMMdd}-{filter.To:yyyyMMdd}{(filter.Region is { } r ? $"-{r}" : "")}.xlsx";
        return File(workbooks.Build(summary, rows), ExcelContentType, name);
    }
}
