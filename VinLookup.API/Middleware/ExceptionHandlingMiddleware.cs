using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace VinLookup.API.Middleware;

public class ExceptionHandlingMiddleware(
    RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment environment)
{
    private const string DatabaseUnavailableMessage = "The database is not available, try again later.";

    // SQL Server errors: timeout, missing table, database cannot be opened, login failed.
    private static readonly int[] UnavailableErrors = [-2, 208, 4060, 18456];

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client went away; there is nobody to answer.
        }
        catch (Exception ex)
        {
            var databaseUnavailable = IsDatabaseUnavailable(ex);
            logger.LogError(ex, databaseUnavailable ? "The database is not available" : "Unhandled exception");
            if (context.Response.HasStarted) throw;

            context.Response.Clear();
            var problem = databaseUnavailable
                ? new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "Service Unavailable",
                    Detail = DatabaseUnavailableMessage
                }
                : new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "An unexpected error occurred",
                    Detail = environment.IsDevelopment() ? ex.ToString() : null
                };
            context.Response.StatusCode = problem.Status!.Value;
            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", context.RequestAborted);
        }
    }

    private static bool IsDatabaseUnavailable(Exception ex) =>
        (ex as SqlException ?? ex.InnerException as SqlException) is { } sql
        && (sql.Class >= 20 || UnavailableErrors.Contains(sql.Number));
}
