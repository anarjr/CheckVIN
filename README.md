# VinLookup

Check a car by its VIN: vehicle details, check digit warning and recall campaigns, with a PDF report,
a side-by-side comparison of 2 or 3 cars and a search history.

The data comes from the free public NHTSA services (USA), so cars built for other markets often have
fewer details.

The details and compare pages also show photos of the model from Wikimedia Commons. They are examples, not photos
of the exact car; each one links to its page with the author and the license.

## Projects

| Project | Purpose |
| --- | --- |
| `VinLookup.API` | ASP.NET Core Web API: NHTSA calls, caching, database, PDF |
| `VinLookup.MVC` | ASP.NET Core MVC site, uses only the API |
| `VinLookup.Tests` | xUnit tests for the API logic |

Stack: .NET 8, EF Core 8 with SQL Server, QuestPDF, Swagger, Bootstrap 5, xUnit.

## Run it

1. Check the `Default` connection string in `VinLookup.API/appsettings.json`. It uses LocalDB; for SQL Express
   change the server to `.\\SQLEXPRESS` (or your own instance name).
2. Create the database, from the solution folder:

   ```
   dotnet tool restore
   dotnet tool run dotnet-ef database update --project VinLookup.API
   ```

   Or in the Visual Studio Package Manager Console, with `VinLookup.API` as both the default project and the
   startup project: `Update-Database`.
3. In Visual Studio, right-click the solution, choose **Configure Startup Projects**, then
   **Multiple startup projects**, and set `VinLookup.API` and `VinLookup.MVC` to **Start**.
4. Press F5. Both projects must start: when only the MVC site runs, it shows "The API is not running."

If every request answers "The database is not available", check that LocalDB starts:
`sqllocaldb start MSSQLLocalDB`. When it fails, the reason is in `error.log` under
`%LOCALAPPDATA%\Microsoft\Microsoft SQL Server Local DB\Instances\MSSQLLocalDB`.

| App | Address |
| --- | --- |
| API (Swagger at `/swagger`) | https://localhost:7101 |
| MVC | https://localhost:7102 |

If you change the API port, update `ApiBaseUrl` in `VinLookup.MVC/appsettings.json`.

## Endpoints

| Method | Route | Result |
| --- | --- | --- |
| GET | `/api/vin/{vin}` | Vehicle details and recalls |
| GET | `/api/vin/{vin}/pdf` | The same as a PDF file |
| GET | `/api/vin/{vin}/photos` | Up to 4 example photos of the model |
| POST | `/api/vin/compare` | Compares 2 or 3 VINs, body `{ "vins": ["...", "..."] }` |
| GET | `/api/vin/history?count=10` | Latest searches, one row per VIN |
| DELETE | `/api/vin/history/{id}` | Deletes one search |

All except the history endpoints share a limit of 30 requests per minute per IP address. The MVC site calls
the API from the server, so all its visitors share one limit; photos count as one request per car.

## Tests

```
dotnet test
```
