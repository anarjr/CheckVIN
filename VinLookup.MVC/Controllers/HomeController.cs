using Microsoft.AspNetCore.Mvc;
using VinLookup.MVC.Models;
using VinLookup.MVC.Services;

namespace VinLookup.MVC.Controllers;

public class HomeController(IVinApiClient api) : Controller
{
    private const int RecentCount = 5;

    /// <param name="vin">Keeps the typed VIN in the input after a failed lookup.</param>
    public async Task<IActionResult> Index(string? vin, CancellationToken cancellationToken)
    {
        var recent = await api.GetHistoryAsync(RecentCount, cancellationToken);
        return View(new HomeViewModel
        {
            Vin = vin,
            RecentSearches = recent.Value ?? [],
            RecentSearchesError = recent.Error
        });
    }

    public IActionResult Error() => View();
}
