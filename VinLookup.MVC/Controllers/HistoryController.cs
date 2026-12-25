using Microsoft.AspNetCore.Mvc;
using VinLookup.MVC.Models;
using VinLookup.MVC.Services;

namespace VinLookup.MVC.Controllers;

public class HistoryController(IVinApiClient api) : Controller
{
    private const int HistoryCount = 50;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var history = await api.GetHistoryAsync(HistoryCount, cancellationToken);
        return View(new HistoryViewModel { Searches = history.Value ?? [], Error = history.Error });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var error = await api.DeleteHistoryAsync(id, cancellationToken);
        if (error is not null) TempData["Error"] = error;
        return RedirectToAction(nameof(Index));
    }
}
