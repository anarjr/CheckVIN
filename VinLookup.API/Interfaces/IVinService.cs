using VinLookup.API.Common;
using VinLookup.API.DTOs;

namespace VinLookup.API.Interfaces;

public interface IVinService
{
    /// <param name="saveSearch">False when the lookup is not a new search (e.g. exporting a PDF).</param>
    Task<ServiceResult<VinResultDto>> DecodeAsync(
        string? vin, CancellationToken cancellationToken = default, bool saveSearch = true);

    Task<ServiceResult<CompareDto>> CompareAsync(
        IReadOnlyList<string?>? vins, CancellationToken cancellationToken = default);

    Task<List<VinSearchDto>> GetHistoryAsync(int count, CancellationToken cancellationToken = default);

    Task<bool> DeleteHistoryAsync(int id, CancellationToken cancellationToken = default);
}
