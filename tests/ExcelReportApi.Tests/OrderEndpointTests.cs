using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ExcelReportApi.Orders;
using Microsoft.AspNetCore.Hosting;

namespace ExcelReportApi.Tests;

[Collection("api")]
public class OrderEndpointTests(ApiFixture api)
{
    private readonly HttpClient client = api.CreateClient();

    // Test orders are dated in 2024, away from the sample data that the report tests read.
    private static object Body(string date = "2024-05-10", string customer = "Test customer", string region = "East", params object[] lines) =>
        new { orderDate = date, region, customerName = customer, lines };

    private async Task<HttpResponseMessage> Post(object body, string? key = ApiFixture.ApiKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders") { Content = JsonContent.Create(body) };
        if (key is not null) request.Headers.Add("X-Api-Key", key);
        return await client.SendAsync(request);
    }

    private async Task<ProductResponse> AnyProduct() =>
        (await client.GetFromJsonAsync<List<ProductResponse>>("/api/products", ApiFixture.Json))![0];

    [Fact]
    public async Task New_order_is_saved_with_the_price_from_the_database()
    {
        var product = await AnyProduct();
        // The client tries to set its own price; the API must ignore it.
        var response = await Post(Body(lines: new { productId = product.Id, quantity = 3, unitPrice = 0.01 }));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var saved = await client.GetFromJsonAsync<OrderResponse>(response.Headers.Location, ApiFixture.Json);
        Assert.Equal("Test customer", saved!.CustomerName);
        Assert.Equal(product.UnitPrice * 3, saved.Total);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong-key")]
    public async Task New_order_needs_the_right_api_key(string? key)
    {
        var product = await AnyProduct();
        var response = await Post(Body(lines: new { productId = product.Id, quantity = 1 }), key);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Without_a_configured_key_nobody_can_add_orders()
    {
        await using var noKey = api.WithWebHostBuilder(b => b.UseSetting("Security:ApiKey", ""));
        using var other = noKey.CreateClient();
        other.DefaultRequestHeaders.Add("X-Api-Key", "");
        var response = await other.PostAsJsonAsync("/api/orders", Body(lines: new { productId = 1, quantity = 1 }));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Incomplete_orders_are_refused_with_400()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Body())).StatusCode); // no lines
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Body(lines: new { productId = 1, quantity = 0 }))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Body(customer: " ", lines: new { productId = 1, quantity = 1 }))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Body(region: "Moon", lines: new { productId = 1, quantity = 1 }))).StatusCode);
    }

    [Fact]
    public async Task Orders_that_break_a_business_rule_are_refused_with_422()
    {
        var product = await AnyProduct();
        var line = new { productId = product.Id, quantity = 1 };
        await AssertRule(Body(date: "2999-01-01", lines: line), "future");
        await AssertRule(Body(lines: new { productId = 999_999, quantity = 1 }), "Unknown product id: 999999");
        await AssertRule(Body(lines: [line, line]), "only once");
    }

    private async Task AssertRule(object body, string expected)
    {
        var response = await Post(body);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(expected, problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Unknown_order_is_404_and_health_is_ok()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/orders/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }
}
