using System.Globalization;
using VinLookup.API.DTOs;
using VinLookup.API.Entities;
using VinLookup.API.Services.Nhtsa;

namespace VinLookup.API.Mappings;

public static class VinMappings
{
    public static VinSearchDto ToDto(this VinSearch search) => new()
    {
        Id = search.Id,
        Vin = search.Vin,
        Make = search.Make,
        Model = search.Model,
        ModelYear = search.ModelYear,
        SearchedAt = search.SearchedAt,
        RecallCount = search.RecallCount
    };

    public static RecallDto ToDto(this NhtsaRecall recall) => new()
    {
        CampaignNumber = recall.CampaignNumber ?? string.Empty,
        ReportReceivedDate = ParseDate(recall.ReportReceivedDate),
        Component = recall.Component,
        Summary = recall.Summary,
        Consequence = recall.Consequence,
        Remedy = recall.Remedy
    };

    public static VinSearch ToEntity(
        this VinResultDto result, string make, string? model, int? modelYear, DateTime searchedAt) => new()
    {
        Vin = result.Vin,
        Make = make,
        Model = model,
        ModelYear = modelYear,
        SearchedAt = searchedAt,
        RecallCount = result.Recalls.Count
    };

    // NHTSA sends recall dates day first.
    private static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
}
