namespace VinLookup.API.DTOs;

public class CompareRequestDto
{
    public List<string?> Vins { get; set; } = [];
}

public class CompareDto
{
    public List<VinResultDto> Results { get; set; } = [];
    public List<CompareRowDto> Rows { get; set; } = [];
}

public class CompareRowDto
{
    public string Label { get; set; } = string.Empty;

    /// <summary>One value per VIN, in request order; "-" when unknown.</summary>
    public List<string> Values { get; set; } = [];

    /// <summary>True when at least two known values differ; unknown values are ignored.</summary>
    public bool IsDifferent { get; set; }
}
