using VinLookup.API.Services.Nhtsa;

namespace VinLookup.API.Interfaces;

public interface INhtsaRecallClient
{
    /// <summary>Returns an empty list when there are no recalls, null when the service failed.</summary>
    Task<IReadOnlyList<NhtsaRecall>?> GetRecallsAsync(
        string make, string model, int modelYear, CancellationToken cancellationToken = default);
}
