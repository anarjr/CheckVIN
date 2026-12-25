using System.Net;
using VinLookup.API.DTOs;
using VinLookup.API.Interfaces;
using VinLookup.API.Mappings;

namespace VinLookup.API.Services.Wikimedia;

public class WikimediaPhotoClient(HttpClient http, ILogger<WikimediaPhotoClient> logger) : ICarPhotoClient
{
    private const int MaxPhotos = 4;
    private const int MinWidth = 400;
    private const int MaxAttempts = 3;
    private const string TooBusyCode = "cirrussearch-too-busy-error";
    private const string SearchUrl =
        "w/api.php?action=query&format=json&generator=search&gsrnamespace=6&gsrlimit=10" +
        "&prop=imageinfo&iiprop=url|mime|extmetadata&iiurlwidth=800&gsrsearch=";

    private static readonly string[] SkippedTitleWords =
        ["logo", "emblem", "badge", "interior", "engine", "diagram", "map", "svg"];

    /// <summary>Wait before the second attempt; twice as long before the third.</summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(1);

    public async Task<IReadOnlyList<CarPhotoDto>> SearchAsync(
        string query, CancellationToken cancellationToken = default)
    {
        try
        {
            var body = await GetWithRetryAsync(SearchUrl + Uri.EscapeDataString(query), cancellationToken);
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

    /// <summary>Returns null when the search failed. "Too busy" is common and usually over within seconds.</summary>
    private async Task<WikimediaResponse?> GetWithRetryAsync(string url, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var response = await http.GetAsync(url, cancellationToken);
            var body = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<WikimediaResponse>(cancellationToken)
                : null;
            if (response.IsSuccessStatusCode && body?.Error is null) return body;

            logger.LogWarning("Wikimedia search attempt {Attempt} failed: status {StatusCode}, error {ErrorCode}",
                attempt, (int)response.StatusCode, body?.Error?.Code);

            var isTemporary = body?.Error?.Code == TooBusyCode
                              || response.StatusCode == HttpStatusCode.TooManyRequests
                              || (int)response.StatusCode >= 500;
            if (!isTemporary || attempt == MaxAttempts) return null;

            await Task.Delay(RetryDelay * attempt, cancellationToken);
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
