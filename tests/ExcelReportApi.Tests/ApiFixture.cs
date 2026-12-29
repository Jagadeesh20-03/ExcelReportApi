using System.Text.Json;
using System.Text.Json.Serialization;
using ExcelReportApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExcelReportApi.Tests;

/// <summary>
/// Starts the real API against a real SQL Server database that exists only for this test run.
/// It uses LocalDB, or the server in the TEST_SQL_CONNECTION environment variable.
/// </summary>
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string ApiKey = "key-used-only-by-the-tests";
    public static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly string connection = new SqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION")
        ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True")
    { InitialCatalog = $"ExcelReportApi_Test_{Guid.NewGuid():N}" }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Sales", connection);
        builder.UseSetting("Database:MigrateAndSeed", "true");
        builder.UseSetting("Security:ApiKey", ApiKey);
    }

    public async Task<T> QueryAsync<T>(Func<SalesDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<SalesDbContext>());
    }

    public Task InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var db = new SalesDbContext(new DbContextOptionsBuilder<SalesDbContext>().UseSqlServer(connection).Options))
            await db.Database.EnsureDeletedAsync();
        await DisposeAsync();
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture>;
