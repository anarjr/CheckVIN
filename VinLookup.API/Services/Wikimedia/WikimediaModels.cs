using System.Text.Json;

namespace VinLookup.API.Services.Wikimedia;

public class WikimediaResponse
{
    /// <summary>Wikimedia reports errors such as "search is too busy" here, with status 200.</summary>
    public WikimediaError? Error { get; set; }

    /// <summary>Missing when nothing was found.</summary>
    public WikimediaQuery? Query { get; set; }
}

public class WikimediaError
{
    public string? Code { get; set; }
}

public class WikimediaQuery
{
    /// <summary>Keyed by page id, so the order means nothing; see <see cref="WikimediaPage.Index"/>.</summary>
    public Dictionary<string, WikimediaPage>? Pages { get; set; }
}

public class WikimediaPage
{
    public string? Title { get; set; }

    /// <summary>Position in the search results, best match first.</summary>
    public int Index { get; set; }
    public List<WikimediaImageInfo>? ImageInfo { get; set; }
}

public class WikimediaImageInfo
{
    public string? Mime { get; set; }
    public string? ThumbUrl { get; set; }
    public int ThumbWidth { get; set; }
    public string? DescriptionUrl { get; set; }

    /// <summary>An object of { value } entries; the value is not always a string.</summary>
    public JsonElement ExtMetadata { get; set; }

    public string? Metadata(string name) =>
        ExtMetadata.ValueKind == JsonValueKind.Object
        && ExtMetadata.TryGetProperty(name, out var entry)
        && entry.ValueKind == JsonValueKind.Object
        && entry.TryGetProperty("value", out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
