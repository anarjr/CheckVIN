using System.Text.Json;
using VinLookup.API.DTOs;
using VinLookup.API.Interfaces;
using VinLookup.API.Mappings;

namespace VinLookup.API.Services.Wikimedia;

public class WikimediaPhotoClient(HttpClient http, ILogger<WikimediaPhotoClient> logger) : ICarPhotoClient
{
    private const int MaxPhotos = 4;
    private const int MinWidth = 400;
    private const string SearchUrl =
        "w/api.php?action=query&format=json&generator=search&gsrnamespace=6&gsrlimit=10" +
        "&prop=imageinfo&iiprop=url|mime|extmetadata&iiurlwidth=800&gsrsearch=";

    private static readonly string[] SkippedTitleWords =
        ["logo", "emblem", "badge", "interior", "engine", "diagram", "map", "svg"];

    public async Task<IReadOnlyList<CarPhotoDto>> SearchAsync(
        string query, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await http.GetAsync(SearchUrl + Uri.EscapeDataString(query), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Wikimedia search returned status {StatusCode}", (int)response.StatusCode);
                return [];
            }

            var body = await response.Content.ReadFromJsonAsync<WikimediaResponse>(cancellationToken);
            if (body?.Error is not null)
            {
                logger.LogWarning("Wikimedia search returned error {ErrorCode}", body.Error.Code);
                return [];
            }

            return (body?.Query?.Pages?.Values ?? Enumerable.Empty<WikimediaPage>())
                .Where(HasUsableTitle)
                .OrderBy(page => page.Index)
                .Select(page => page.ImageInfo?.FirstOrDefault())
                .OfType<WikimediaImageInfo>()
                .Where(IsUsable)
                .Take(MaxPhotos)
                .Select(image => image.ToDto())
                .ToList();
        }
        // A cancellation requested by the caller is passed on; everything else means "no photos".
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Wikimedia search failed");
            return [];
        }
    }

    private static bool HasUsableTitle(WikimediaPage page) =>
        page.Title is not null
        && !SkippedTitleWords.Any(word => page.Title.Contains(word, StringComparison.OrdinalIgnoreCase));

    private static bool IsUsable(WikimediaImageInfo image) =>
        image.Mime is "image/jpeg" or "image/png"
        && image.ThumbWidth >= MinWidth
        && IsHttps(image.ThumbUrl)
        && IsHttps(image.DescriptionUrl)
        && !string.IsNullOrWhiteSpace(image.Metadata("LicenseShortName"));

    // Both URLs end up in the HTML of the site.
    private static bool IsHttps(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
