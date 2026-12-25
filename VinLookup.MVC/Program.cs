using VinLookup.MVC.Services;

var builder = WebApplication.CreateBuilder(args);

var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
if (string.IsNullOrWhiteSpace(apiBaseUrl))
    throw new InvalidOperationException("ApiBaseUrl is missing in appsettings.json.");

builder.Services.AddControllersWithViews();

// The default HttpClient loggers write the request URL, which contains the VIN, at Information level.
builder.Services.AddHttpClient<IVinApiClient, VinApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");

    // Comparing three VINs can take the API up to six external calls of 10 seconds each.
    client.Timeout = TimeSpan.FromSeconds(75);
}).RemoveAllLoggers();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute("vin", "Vin/{action}/{vin}", new { controller = "Vin" },
    new { action = "Details|Pdf|Photos" });
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();
