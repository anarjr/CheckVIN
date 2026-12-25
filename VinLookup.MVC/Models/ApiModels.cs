namespace VinLookup.MVC.Models;

// The JSON contract of VinLookup.API.

public record VinResult(
    string Vin,
    bool IsCheckDigitValid,
    List<string> Warnings,
    List<VinField> Fields,
    List<string> MissingFields,
    List<Recall> Recalls,
    bool RecallsChecked)
{
    /// <summary>For example "2003 HONDA Accord".</summary>
    public string DisplayName => string.Join(" ",
        new[] { "Model year", "Make", "Model" }
            .Select(label => Fields.FirstOrDefault(f => f.Label == label)?.Value)
            .Where(value => value is not null));
}

public record VinField(string Label, string Value);

public record Recall(
    string CampaignNumber,
    DateOnly? ReportReceivedDate,
    string? Component,
    string? Summary,
    string? Consequence,
    string? Remedy);

public record CarPhoto(string ThumbUrl, string PageUrl, string Author, string License);

public record CompareResult(List<VinResult> Results, List<CompareRow> Rows);

public record CompareRow(string Label, List<string> Values, bool IsDifferent);

public record VinSearch(
    int Id, string Vin, string? Make, string? Model, int? ModelYear, DateTime SearchedAt, int RecallCount);
