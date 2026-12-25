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

    /// <summary>Shows the form; compares as soon as at least two VINs are given.</summary>
    public async Task<IActionResult> Compare(string?[] vins, CancellationToken cancellationToken)
    {
        var model = new CompareViewModel();
        for (var i = 0; i < Math.Min(vins.Length, model.Vins.Length); i++) model.Vins[i] = vins[i];

        var filled = model.Vins.Where(vin => !string.IsNullOrWhiteSpace(vin)).Select(vin => vin!).ToList();
        if (filled.Count >= 2)
        {
            var result = await api.CompareAsync(filled, cancellationToken);
            model.Result = result.Value;
            model.Error = result.Error;
        }

        return View(model);
    }
}
