using VinLookup.API.Services.Nhtsa;

namespace VinLookup.API.Interfaces;

public interface INhtsaDecodeClient
{
    /// <summary>Returns null when the service failed; never throws for service failures.</summary>
    Task<NhtsaVehicle?> DecodeAsync(string vin, CancellationToken cancellationToken = default);
}
