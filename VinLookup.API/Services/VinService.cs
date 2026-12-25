using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VinLookup.API.Common;
using VinLookup.API.Data;
using VinLookup.API.DTOs;
using VinLookup.API.Entities;
using VinLookup.API.Interfaces;
using VinLookup.API.Mappings;
using VinLookup.API.Services.Nhtsa;

namespace VinLookup.API.Services;

public class VinService(
    INhtsaDecodeClient decodeClient,
    INhtsaRecallClient recallClient,
    IMemoryCache cache,
    AppDbContext db) : IVinService
{
    public const string InvalidVinMessage =
        "A VIN must have exactly 17 characters: digits and letters, without I, O and Q.";
    public const string UnavailableMessage = "VIN service is unavailable, try again later";
    public const string NotFoundMessage = "No information found for this VIN";
    public const string CheckDigitWarning =
        "The check digit (position 9) does not match. This is common for cars built outside North America, " +
        "but it can also mean a typing mistake.";

    private const string Unknown = "-";
    private const int MaxHistoryCount = 100;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(7);

    // A failed recall check must not hide real recalls for a week.
    private static readonly TimeSpan RecallFailureCacheDuration = TimeSpan.FromMinutes(5);

    // Defines the labels and their display order.
    private static readonly (string Label, Func<NhtsaVehicle, string?> Read)[] FieldMap =
    [
        (FieldLabels.Make, v => v.Make),
        (FieldLabels.Model, v => v.Model),
        (FieldLabels.Series, v => v.Series),
        (FieldLabels.ModelYear, v => v.ModelYear),
        ("Trim", v => v.Trim),
        ("Body class", v => v.BodyClass),
        ("Engine displacement (L)", v => FormatDisplacement(v.DisplacementL)),
        ("Engine cylinders", v => v.EngineCylinders),
        ("Fuel type", v => v.FuelTypePrimary),
        ("Electrification level", v => v.ElectrificationLevel),
        ("Drive type", v => v.DriveType),
        ("Transmission", v => v.TransmissionStyle),
        ("Doors", v => v.Doors),
        ("Plant country", v => v.PlantCountry),
        ("Plant city", v => v.PlantCity),
        ("Manufacturer", v => v.Manufacturer),
        ("Vehicle type", v => v.VehicleType)
    ];

    private sealed record CachedLookup(VinResultDto Result, string Make, string? Model, int? ModelYear);

    public async Task<ServiceResult<VinResultDto>> DecodeAsync(
        string? vin, CancellationToken cancellationToken = default, bool saveSearch = true)
    {
        var normalized = VinRules.Normalize(vin);
        if (normalized is null)
            return ServiceResult<VinResultDto>.Fail(ServiceStatus.Invalid, InvalidVinMessage);

        var cacheKey = $"vin:{normalized}";
        if (!cache.TryGetValue(cacheKey, out CachedLookup? lookup) || lookup is null)
        {
            var vehicle = await decodeClient.DecodeAsync(normalized, cancellationToken);
            if (vehicle is null)
                return ServiceResult<VinResultDto>.Fail(ServiceStatus.Unavailable, UnavailableMessage);

            var make = Clean(vehicle.Make);
            if (make is null)
                return ServiceResult<VinResultDto>.Fail(ServiceStatus.NotFound, NotFoundMessage);

            (lookup, var recallServiceFailed) = await BuildLookupAsync(normalized, make, vehicle, cancellationToken);
            cache.Set(cacheKey, lookup, recallServiceFailed ? RecallFailureCacheDuration : CacheDuration);
        }

        if (saveSearch) await SaveSearchAsync(lookup, cancellationToken);
        return ServiceResult<VinResultDto>.Ok(lookup.Result);
    }

    public async Task<ServiceResult<CompareDto>> CompareAsync(
        IReadOnlyList<string?>? vins, CancellationToken cancellationToken = default)
    {
        if (vins is null || vins.Count is < 2 or > 3)
            return InvalidCompare("Provide 2 or 3 VINs to compare.");

        var normalized = vins.Select(VinRules.Normalize).ToList();
        var invalidIndex = normalized.IndexOf(null);
        if (invalidIndex >= 0)
            return InvalidCompare($"VIN {invalidIndex + 1} is not valid. {InvalidVinMessage}");

        if (normalized.Distinct().Count() != normalized.Count)
            return InvalidCompare("The VINs to compare must be different.");

        // Sequential on purpose: the lookups share one DbContext, which is not thread-safe.
        var results = new List<VinResultDto>();
        foreach (var vin in normalized)
        {
            var result = await DecodeAsync(vin, cancellationToken);
            if (result.Status != ServiceStatus.Ok)
                return ServiceResult<CompareDto>.Fail(result.Status, $"{vin}: {result.Error}");
            results.Add(result.Value!);
        }

        return ServiceResult<CompareDto>.Ok(new CompareDto { Results = results, Rows = BuildRows(results) });

        static ServiceResult<CompareDto> InvalidCompare(string error) =>
            ServiceResult<CompareDto>.Fail(ServiceStatus.Invalid, error);
    }

    public async Task<List<VinSearchDto>> GetHistoryAsync(int count, CancellationToken cancellationToken = default)
    {
        var searches = await db.VinSearches
            .AsNoTracking()
            .OrderByDescending(x => x.SearchedAt)
            .ThenByDescending(x => x.Id)
            .Take(Math.Clamp(count, 1, MaxHistoryCount))
            .ToListAsync(cancellationToken);

        return searches.Select(x => x.ToDto()).ToList();
    }

    public async Task<bool> DeleteHistoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var search = await db.VinSearches.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (search is null) return false;

        db.VinSearches.Remove(search);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<(CachedLookup Lookup, bool RecallServiceFailed)> BuildLookupAsync(
        string vin, string make, NhtsaVehicle vehicle, CancellationToken cancellationToken)
    {
        var model = Clean(vehicle.Model);
        int? year = int.TryParse(vehicle.ModelYear, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

        var canCheckRecalls = model is not null && year is not null;
        var recalls = canCheckRecalls
            ? await recallClient.GetRecallsAsync(make, model!, year!.Value, cancellationToken)
            : null;

        var result = new VinResultDto
        {
            Vin = vin,
            IsCheckDigitValid = VinRules.IsCheckDigitValid(vin),
            RecallsChecked = recalls is not null,
            Recalls = (recalls ?? [])
                .Select(r => r.ToDto())
                .OrderByDescending(r => r.ReportReceivedDate)
                .ToList()
        };

        if (!result.IsCheckDigitValid) result.Warnings.Add(CheckDigitWarning);

        foreach (var (label, read) in FieldMap)
        {
            var value = Clean(read(vehicle));
            if (value is null) result.MissingFields.Add(label);
            else result.Fields.Add(new VinFieldDto { Label = label, Value = value });
        }

        return (new CachedLookup(result, make, model, year), canCheckRecalls && recalls is null);
    }

    private async Task SaveSearchAsync(CachedLookup lookup, CancellationToken cancellationToken)
    {
        try
        {
            await AddOrUpdateSearchAsync(lookup, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request added or deleted the row for this VIN in the meantime; start again from the current row.
            db.ChangeTracker.Clear();
            await AddOrUpdateSearchAsync(lookup, cancellationToken);
        }
    }

    private async Task AddOrUpdateSearchAsync(CachedLookup lookup, CancellationToken cancellationToken)
    {
        var vin = lookup.Result.Vin;
        var search = await db.VinSearches.FirstOrDefaultAsync(x => x.Vin == vin, cancellationToken);
        if (search is null)
        {
            search = new VinSearch { Vin = vin };
            db.VinSearches.Add(search);
        }

        search.Make = lookup.Make;
        search.Model = lookup.Model;
        search.ModelYear = lookup.ModelYear;
        search.SearchedAt = DateTime.UtcNow;
        search.RecallCount = lookup.Result.Recalls.Count;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static List<CompareRowDto> BuildRows(List<VinResultDto> results)
    {
        var rows = new List<CompareRowDto>();
        foreach (var (label, _) in FieldMap)
        {
            var values = results
                .Select(r => r.Fields.FirstOrDefault(f => f.Label == label)?.Value ?? Unknown)
                .ToList();
            if (values.All(v => v == Unknown)) continue;

            rows.Add(new CompareRowDto
            {
                Label = label,
                Values = values,
                IsDifferent = values
                    .Select(v => v.Trim())
                    .Where(v => v != Unknown)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count() > 1
            });
        }
        return rows;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // NHTSA converts from cubic inches and returns values like "2.998832712".
    private static string? FormatDisplacement(string? value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var liters)
            ? liters.ToString("0.0", CultureInfo.InvariantCulture)
            : value;
}
