namespace VinLookup.API.DTOs;

public class VinSearchDto
{
    public int Id { get; set; }
    public string Vin { get; set; } = string.Empty;
    public string? Make { get; set; }
    public string? Model { get; set; }
    public int? ModelYear { get; set; }
    public DateTime SearchedAt { get; set; }
    public int RecallCount { get; set; }
}
