using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VinLookup.API.Common;
using VinLookup.API.DTOs;
using VinLookup.API.Interfaces;

namespace VinLookup.API.Controllers;

[ApiController]
[Route("api/vin")]
public class VinController(
    IVinService vinService, IVinPdfService pdfService, ICarPhotoService photoService) : ControllerBase
{
    public const string RateLimitPolicy = "vin";

    [HttpGet("{vin}")]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType<VinResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(string vin, CancellationToken cancellationToken)
    {
        var result = await vinService.DecodeAsync(vin, cancellationToken);
        return result.Status == ServiceStatus.Ok ? Ok(result.Value) : Error(result.Status, result.Error);
    }

    [HttpGet("{vin}/pdf")]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> GetPdf(string vin, CancellationToken cancellationToken)
    {
        var result = await vinService.DecodeAsync(vin, cancellationToken, saveSearch: false);
        return result.Status == ServiceStatus.Ok
            ? File(pdfService.Generate(result.Value!), "application/pdf", $"vin-{result.Value!.Vin}.pdf")
            : Error(result.Status, result.Error);
    }

    /// <summary>Example photos of the model; separate from the lookup, so the lookup does not wait for them.</summary>
    [HttpGet("{vin}/photos")]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType<List<CarPhotoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPhotos(string vin, CancellationToken cancellationToken)
    {
        var result = await photoService.GetPhotosAsync(vin, cancellationToken);
        return result.Status == ServiceStatus.Ok ? Ok(result.Value) : Error(result.Status, result.Error);
    }

    [HttpPost("compare")]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType<CompareDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Compare(CompareRequestDto request, CancellationToken cancellationToken)
    {
        var result = await vinService.CompareAsync(request.Vins, cancellationToken);
        return result.Status == ServiceStatus.Ok ? Ok(result.Value) : Error(result.Status, result.Error);
    }

    [HttpGet("history")]
    public async Task<ActionResult<List<VinSearchDto>>> History(
        CancellationToken cancellationToken, [FromQuery] int count = 10) =>
        await vinService.GetHistoryAsync(count, cancellationToken);

    [HttpDelete("history/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteHistory(int id, CancellationToken cancellationToken) =>
        await vinService.DeleteHistoryAsync(id, cancellationToken)
            ? NoContent()
            : Error(ServiceStatus.NotFound, "This search no longer exists");

    private ObjectResult Error(ServiceStatus status, string? message) => Problem(
        detail: message,
        statusCode: status switch
        {
            ServiceStatus.Invalid => StatusCodes.Status400BadRequest,
            ServiceStatus.NotFound => StatusCodes.Status404NotFound,
            ServiceStatus.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        });
}
