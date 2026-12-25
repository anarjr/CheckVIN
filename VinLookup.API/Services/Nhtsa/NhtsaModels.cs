using System.Text.Json.Serialization;

namespace VinLookup.API.Services.Nhtsa;

public class NhtsaDecodeResponse
{
    public List<NhtsaVehicle>? Results { get; set; }
}

/// <summary>The subset of DecodeVinValues we use. NHTSA sends every value as a string, "" = unknown.</summary>
public class NhtsaVehicle
{
    public string? Make { get; set; }
    public string? Model { get; set; }
    public string? Series { get; set; }
    public string? ModelYear { get; set; }
    public string? Trim { get; set; }
    public string? BodyClass { get; set; }
    public string? DisplacementL { get; set; }
    public string? EngineCylinders { get; set; }
    public string? FuelTypePrimary { get; set; }
    public string? ElectrificationLevel { get; set; }
    public string? DriveType { get; set; }
    public string? TransmissionStyle { get; set; }
    public string? Doors { get; set; }
    public string? PlantCountry { get; set; }
    public string? PlantCity { get; set; }
    public string? Manufacturer { get; set; }
    public string? VehicleType { get; set; }
}

public class NhtsaRecallResponse
{
    [JsonPropertyName("results")]
    public List<NhtsaRecall>? Results { get; set; }
}

public class NhtsaRecall
{
    [JsonPropertyName("NHTSACampaignNumber")]
    public string? CampaignNumber { get; set; }

    /// <summary>Day first: dd/MM/yyyy.</summary>
    public string? ReportReceivedDate { get; set; }
    public string? Component { get; set; }
    public string? Summary { get; set; }
    public string? Consequence { get; set; }
    public string? Remedy { get; set; }
}
