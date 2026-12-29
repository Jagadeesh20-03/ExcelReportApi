# Excel Report API

An ASP.NET Core Web API that turns sales orders in SQL Server into JSON summaries and Excel workbooks. The workbook has a summary with a chart, a data table and a pivot table.

It is a personal sample project. All products, customers and orders are made up, and it contains no code or data from any employer.

## Built with

C# · .NET 10 · ASP.NET Core Web API · Entity Framework Core · SQL Server · EPPlus · xUnit

## Endpoints

| Method | Address | What it does |
|---|---|---|
| GET | `/api/products` | All products |
| GET | `/api/orders/{id}` | One order with its lines |
| POST | `/api/orders` | Adds an order (needs the `X-Api-Key` header) |
| GET | `/api/reports/sales?from=2026-01-01&to=2026-06-30` | Totals as JSON. `&region=North` is optional |
| GET | `/api/reports/sales/excel?from=2026-01-01&to=2026-06-30` | The same report as an Excel file |
| GET | `/health` | Says that the API is running (it doesn't check the database) |

## Run it

You need the .NET 10 SDK and SQL Server LocalDB, which comes with Visual Studio.

```powershell
dotnet run --project src/ExcelReportApi
```

The first start creates the database and fills it with 240 sample orders. Then open http://localhost:5180/swagger.

To add orders, choose a key. It is kept outside the project folder:

```powershell
dotnet user-secrets set "Security:ApiKey" "<your key>" --project src/ExcelReportApi
```

## Run the tests

```powershell
dotnet test
```

The tests start the real API against a real SQL Server database, which is created for the run and deleted afterwards. To use another server than LocalDB, set `TEST_SQL_CONNECTION`.

## How it is organised

```
src/ExcelReportApi
  Controllers/     HTTP only: addresses, status codes, file download
  Orders/          Creating and reading orders, business rules
  Reports/         Report queries and the Excel workbook
  Data/            EF Core context, migrations, sample data
  Security/        API key check
  ErrorHandling/   Business rule errors as 422 responses
tests/ExcelReportApi.Tests
```

## Decisions worth knowing

- **SQL Server does the adding up.** The summary groups in the database, so only one row per category is sent to the API.
- **Prices are copied to the order line**, so a later price change doesn't change old reports. The client can't send a price.
- **The pivot is a real Excel pivot table**, so it can be filtered and rearranged. Excel fills in its numbers when the file opens; other viewers may show it empty. The Summary and Data sheets hold plain values.
- **Text stays text.** A customer called `=1+1` can't become a formula in Excel.
- **Exports have limits:** 366 days, 50,000 rows, and 10 files a minute for each client.
- **Without a configured key, nobody can add orders.**

## Not included

This is a sample, not a finished product. Reading is open to everyone, there are no user accounts, and it has not been deployed. The export is built in memory, so much larger reports would need a background job.

## EPPlus licence

This project uses [EPPlus](https://epplussoftware.com) under the [Polyform Noncommercial licence](https://polyformproject.org/licenses/noncommercial/1.0.0). Commercial use needs a paid EPPlus licence.
