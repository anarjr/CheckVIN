using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using VinLookup.API.Controllers;
using VinLookup.API.Data;
using VinLookup.API.Interfaces;
using VinLookup.API.Middleware;
using VinLookup.API.Services;
using VinLookup.API.Services.Nhtsa;
using VinLookup.API.Services.Wikimedia;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddMemoryCache();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// The default HttpClient loggers write the request URL, which contains the VIN, at Information level.
builder.Services.AddHttpClient<INhtsaDecodeClient, NhtsaDecodeClient>(client =>
{
    client.BaseAddress = new Uri("https://vpic.nhtsa.dot.gov/");
    client.Timeout = TimeSpan.FromSeconds(10);
}).RemoveAllLoggers();
builder.Services.AddHttpClient<INhtsaRecallClient, NhtsaRecallClient>(client =>
{
    client.BaseAddress = new Uri("https://api.nhtsa.gov/");
    client.Timeout = TimeSpan.FromSeconds(10);
}).RemoveAllLoggers();
builder.Services.AddHttpClient<ICarPhotoClient, WikimediaPhotoClient>(client =>
{
    client.BaseAddress = new Uri("https://commons.wikimedia.org/");
    client.Timeout = TimeSpan.FromSeconds(10);

    // Wikimedia blocks clients without a descriptive User-Agent.
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "VinLookup/1.0 (student project; https://github.com/anarjr/CheckVIN)");
}).RemoveAllLoggers();

builder.Services.AddScoped<IVinService, VinService>();
builder.Services.AddScoped<ICarPhotoService, CarPhotoService>();
builder.Services.AddSingleton<IVinPdfService, VinPdfService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(VinController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
    options.OnRejected = async (context, cancellationToken) =>
        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = "Too many requests, wait a minute and try again"
        }, options: null, contentType: "application/problem+json", cancellationToken);
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.MapControllers();

app.Run();
