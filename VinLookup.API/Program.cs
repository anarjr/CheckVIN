using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using VinLookup.API.Data;
using VinLookup.API.Interfaces;
using VinLookup.API.Services;
using VinLookup.API.Services.Nhtsa;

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

builder.Services.AddScoped<IVinService, VinService>();
builder.Services.AddSingleton<IVinPdfService, VinPdfService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
