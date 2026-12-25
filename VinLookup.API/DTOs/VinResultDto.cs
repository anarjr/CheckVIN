namespace VinLookup.API.DTOs;

public class VinResultDto
{
    public string Vin { get; set; } = string.Empty;
    public bool IsCheckDigitValid { get; set; }
    public List<string> Warnings { get; set; } = [];

    /// <summary>Only the values NHTSA knows.</summary>
    public List<VinFieldDto> Fields { get; set; } = [];

    /// <summary>Labels of the values NHTSA does not know.</summary>
    public List<string> MissingFields { get; set; } = [];

    public List<RecallDto> Recalls { get; set; } = [];

    /// <summary>False when make/model/year were unknown or the recall service failed.</summary>
    public bool RecallsChecked { get; set; }
}

public class VinFieldDto
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public class RecallDto
{
    public string CampaignNumber { get; set; } = string.Empty;
    public DateOnly? ReportReceivedDate { get; set; }
    public string? Component { get; set; }
    public string? Summary { get; set; }
    public string? Consequence { get; set; }
    public string? Remedy { get; set; }
}
