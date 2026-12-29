using System.Net;
using System.Net.Http.Json;
using ExcelReportApi.Controllers;
using ExcelReportApi.Models;
using ExcelReportApi.Reports;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;

namespace ExcelReportApi.Tests;

[Collection("api")]
public class ReportEndpointTests(ApiFixture api)
{
    private const string Url = "/api/reports/sales";
    private readonly HttpClient client = api.CreateClient();

    [Fact]
    public async Task Summary_matches_the_orders_in_the_database()
    {
        var from = new DateOnly(2026, 2, 1);
        var to = new DateOnly(2026, 3, 31);
        // Worked out here in C#, separately from the SQL that the API uses.
        var lines = await api.QueryAsync(db => db.OrderLines.Include(l => l.Order).AsNoTracking().ToListAsync());
        var expected = lines.Where(l => l.Order!.OrderDate >= from && l.Order.OrderDate <= to && l.Order.Region == Region.West).ToList();

        var summary = await client.GetFromJsonAsync<SalesSummary>($"{Url}?from=2026-02-01&to=2026-03-31&region=West", ApiFixture.Json);

        Assert.NotEmpty(expected);
        Assert.Equal(expected.Sum(l => l.Quantity * l.UnitPrice), summary!.Revenue);
        Assert.Equal(expected.Sum(l => l.Quantity), summary.UnitsSold);
        Assert.Equal(expected.Select(l => l.OrderId).Distinct().Count(), summary.Orders);
    }

    [Fact]
    public async Task Excel_file_has_the_same_total_as_the_json_summary()
    {
        const string period = "?from=2026-01-01&to=2026-03-31&region=North";
        var summary = await client.GetFromJsonAsync<SalesSummary>(Url + period, ApiFixture.Json);
        var response = await client.GetAsync($"{Url}/excel{period}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(SalesReportsController.ExcelContentType, response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("sales-20260101-20260331-North.xlsx", response.Content.Headers.ContentDisposition!.FileName);

        using var package = new ExcelPackage(await response.Content.ReadAsStreamAsync());
        var data = package.Workbook.Worksheets["Data"];
        var rows = Enumerable.Range(2, data.Dimension.End.Row - 1).ToList();
        Assert.NotEmpty(rows);
        Assert.All(rows, r => Assert.Equal("North", data.Cells[r, 4].Text));
        Assert.Equal(summary!.Revenue, rows.Sum(r => data.Cells[r, 10].GetValue<decimal>()));
    }

    [Fact]
    public async Task Period_without_orders_gives_an_empty_report()
    {
        var response = await client.GetAsync($"{Url}/excel?from=2020-01-01&to=2020-01-31");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?from=2026-01-01")]
    [InlineData("?from=2026-03-01&to=2026-01-01")]
    [InlineData("?from=2025-01-01&to=2026-06-30")]
    [InlineData("?from=not-a-date&to=2026-01-01")]
    [InlineData("?from=2026-01-01&to=2026-01-31&region=Moon")]
    [InlineData("?from=2026-01-01&to=2026-01-31&region=99")]
    public async Task Wrong_filters_are_refused(string query)
    {
        var response = await client.GetAsync(Url + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Eleventh_excel_request_in_a_minute_is_refused()
    {
        // A second copy of the API, so this doesn't use up the limit of the other tests.
        await using var separate = api.WithWebHostBuilder(_ => { });
        using var other = separate.CreateClient();
        const string url = $"{Url}/excel?from=2020-01-01&to=2020-01-02";

        for (var i = 0; i < 10; i++) Assert.Equal(HttpStatusCode.OK, (await other.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await other.GetAsync(url)).StatusCode);
    }
}
