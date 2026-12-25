namespace VinLookup.API.DTOs;

/// <summary>An example photo of the car model, not of the exact car.</summary>
public class CarPhotoDto
{
    public string ThumbUrl { get; set; } = string.Empty;

    /// <summary>The Wikimedia Commons page of the photo.</summary>
    public string PageUrl { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string License { get; set; } = string.Empty;
}
