using VinLookup.MVC.Models;

namespace VinLookup.MVC.Services;

/// <summary>Wraps VinLookup.API. API failures come back as messages, not exceptions.</summary>
public interface IVinApiClient
{
    Task<ApiResult<VinResult>> DecodeAsync(string? vin, CancellationToken cancellationToken = default);

    /// <summary>The caller owns the returned stream.</summary>
    Task<ApiResult<Stream>> GetPdfAsync(string? vin, CancellationToken cancellationToken = default);

    /// <summary>Example photos of the model; the list can be empty.</summary>
    Task<ApiResult<List<CarPhoto>>> GetPhotosAsync(string? vin, CancellationToken cancellationToken = default);

    Task<ApiResult<CompareResult>> CompareAsync(
        IEnumerable<string> vins, CancellationToken cancellationToken = default);

    Task<ApiResult<List<VinSearch>>> GetHistoryAsync(int count, CancellationToken cancellationToken = default);

    /// <summary>Returns null on success, otherwise the error message.</summary>
    Task<string?> DeleteHistoryAsync(int id, CancellationToken cancellationToken = default);
}
