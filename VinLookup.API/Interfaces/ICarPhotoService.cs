using VinLookup.API.Common;
using VinLookup.API.DTOs;

namespace VinLookup.API.Interfaces;

public interface ICarPhotoService
{
    /// <summary>Example photos of the car model. An empty list is a normal result.</summary>
    Task<ServiceResult<IReadOnlyList<CarPhotoDto>>> GetPhotosAsync(
        string? vin, CancellationToken cancellationToken = default);
}
