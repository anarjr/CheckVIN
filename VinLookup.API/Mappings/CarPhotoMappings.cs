using System.Net;
using System.Text.RegularExpressions;
using VinLookup.API.DTOs;
using VinLookup.API.Services.Wikimedia;

namespace VinLookup.API.Mappings;

public static partial class CarPhotoMappings
{
    private const int MaxAuthorLength = 80;
    private const string UnknownAuthor = "Unknown author";

    public static CarPhotoDto ToDto(this WikimediaImageInfo image) => new()
    {
        ThumbUrl = image.ThumbUrl ?? string.Empty,
        PageUrl = image.DescriptionUrl ?? string.Empty,
        Author = ToAuthor(image.Metadata("Artist")),
        License = image.Metadata("LicenseShortName")?.Trim() ?? string.Empty
    };

    // The artist is an HTML fragment, usually a link to the user page.
    private static string ToAuthor(string? html)
    {
        var text = WebUtility.HtmlDecode(HtmlTag().Replace(html ?? string.Empty, " "));
        text = Whitespace().Replace(text, " ").Trim();
        if (text.Length == 0) return UnknownAuthor;
        return text.Length <= MaxAuthorLength ? text : text[..MaxAuthorLength].TrimEnd();
    }

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex HtmlTag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
