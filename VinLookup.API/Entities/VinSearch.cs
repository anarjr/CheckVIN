namespace VinLookup.API.Entities;

/// <summary>One row per VIN, updated on every lookup; feeds the "recent searches" history.</summary>
public class VinSearch
{
    public int Id { get; set; }
    public string Vin { get; set; } = string.Empty;
    public string? Make { get; set; }
    public string? Model { get; set; }
    public int? ModelYear { get; set; }
    public DateTime SearchedAt { get; set; }
    public int RecallCount { get; set; }
}
