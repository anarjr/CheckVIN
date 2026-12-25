using Microsoft.AspNetCore.Mvc;
using VinLookup.MVC.Models;
using VinLookup.MVC.Services;

namespace VinLookup.MVC.Controllers;

public class VinController(IVinApiClient api) : Controller
{
    public async Task<IActionResult> Details(string? vin, CancellationToken cancellationToken)
    {
        var result = await api.DecodeAsync(vin, cancellationToken);
        if (result.IsSuccess) return View(result.Value);

        TempData["Error"] = result.Error;
        return RedirectToAction("Index", "Home", new { vin });
    }

    public async Task<IActionResult> Pdf(string? vin, CancellationToken cancellationToken)
    {
        var result = await api.GetPdfAsync(vin, cancellationToken);
        if (result.IsSuccess) return File(result.Value, "application/pdf", $"vin-{vin}.pdf");

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { vin });
    }
}
