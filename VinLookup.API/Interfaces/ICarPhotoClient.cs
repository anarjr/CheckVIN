using VinLookup.API.DTOs;

namespace VinLookup.API.Interfaces;

public interface ICarPhotoClient
{
    /// <summary>Returns the usable photos, best match first. Empty when none were found or the search failed.</summary>
    Task<IReadOnlyList<CarPhotoDto>> SearchAsync(string query, CancellationToken cancellationToken = default);
}
