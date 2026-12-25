using Microsoft.Extensions.Caching.Memory;
using VinLookup.API.Common;
using VinLookup.API.DTOs;
using VinLookup.API.Interfaces;

namespace VinLookup.API.Services;

public class CarPhotoService(IVinService vinService, ICarPhotoClient photoClient, IMemoryCache cache)
    : ICarPhotoService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(30);

    // An empty result can also mean that the search failed.
    private static readonly TimeSpan EmptyCacheDuration = TimeSpan.FromHours(1);

    public async Task<ServiceResult<IReadOnlyList<CarPhotoDto>>> GetPhotosAsync(
        string? vin, CancellationToken cancellationToken = default)
    {
        var decoded = await vinService.DecodeAsync(vin, cancellationToken, saveSearch: false);
        if (decoded.Status != ServiceStatus.Ok)
            return ServiceResult<IReadOnlyList<CarPhotoDto>>.Fail(decoded.Status, decoded.Error!);

        var make = Field(decoded.Value!, FieldLabels.Make);
        var model = Field(decoded.Value!, FieldLabels.Model);
        var year = Field(decoded.Value!, FieldLabels.ModelYear);
        var series = Field(decoded.Value!, FieldLabels.Series);

        // The make alone would find photos of any of its models.
        if (make is null || model is null) return ServiceResult<IReadOnlyList<CarPhotoDto>>.Ok([]);

        var cacheKey = $"photos:{make}|{model}|{year}".ToUpperInvariant();
        if (!cache.TryGetValue(cacheKey, out IReadOnlyList<CarPhotoDto>? photos) || photos is null)
        {
            photos = await SearchAsync(Queries(make, model, year, series), cancellationToken);
            cache.Set(cacheKey, photos, photos.Count > 0 ? CacheDuration : EmptyCacheDuration);
        }

        return ServiceResult<IReadOnlyList<CarPhotoDto>>.Ok(photos);
    }

    private async Task<IReadOnlyList<CarPhotoDto>> SearchAsync(
        IEnumerable<string> queries, CancellationToken cancellationToken)
    {
        foreach (var query in queries)
        {
            var photos = await photoClient.SearchAsync(query, cancellationToken);
            if (photos.Count > 0) return photos;
        }
        return [];
    }

    private static IEnumerable<string> Queries(string make, string model, string? year, string? series)
    {
        if (year is not null) yield return $"{year} {make} {model}";
        yield return $"{make} {model}";
        if (series is not null) yield return $"{make} {model} {series}";
    }

    private static string? Field(VinResultDto result, string label) =>
        result.Fields.FirstOrDefault(f => f.Label == label)?.Value;
}
