using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using VinLookup.API.Common;
using VinLookup.API.Data;
using VinLookup.API.DTOs;
using VinLookup.API.Services;
using VinLookup.API.Services.Nhtsa;
using VinLookup.API.Services.Wikimedia;

namespace VinLookup.Tests;

public sealed class CarPhotoServiceTests : IDisposable
{
    private const string Vin = "WBA3A5C51DF358246";
    private const string Busy = """{"error":{"code":"cirrussearch-too-busy-error"}}""";
    private const string Empty = """{"batchcomplete":""}""";

    private readonly FakeDecodeClient _decode = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly AppDbContext _db = new(
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly RecordingHttpHandler _http;
    private readonly CarPhotoService _service;

    private Func<string, HttpResponseMessage> _answer = _ => Json(Empty);

    public CarPhotoServiceTests()
    {
        _http = new RecordingHttpHandler(request => _answer(Query(request.RequestUri!)));
        var photoClient = new WikimediaPhotoClient(
            new HttpClient(_http) { BaseAddress = new Uri("https://commons.test/") },
            NullLogger<WikimediaPhotoClient>.Instance) { RetryDelay = TimeSpan.Zero };
        _service = new CarPhotoService(
            new VinService(_decode, new FakeRecallClient(), _cache, _db), photoClient, _cache);

        _decode.Vehicles[Vin] = new NhtsaVehicle
        {
            Make = "BMW", Model = "328i", ModelYear = "2013", Series = "3-Series"
        };
    }

    public void Dispose()
    {
        _db.Dispose();
        _cache.Dispose();
    }

    [Fact]
    public async Task Search_NothingFound_TriesAllQueriesInOrder()
    {
        Assert.Empty(await GetAsync());
        Assert.Equal(["2013 BMW 328i", "BMW 328i", "BMW 328i 3-Series"], _http.Requests.Select(Query));
    }

    [Fact]
    public async Task Search_StopsAtFirstQueryWithAUsablePhoto()
    {
        _answer = query => query == "BMW 328i"
            ? Json(Pages(Page("BMW 328i.jpg")))
            : Json(Pages(Page("BMW logo.jpg")));

        Assert.Single(await GetAsync());
        Assert.Equal(["2013 BMW 328i", "BMW 328i"], _http.Requests.Select(Query));
    }

    [Fact]
    public async Task Search_UnknownYearAndSeries_UsesMakeAndModelOnly()
    {
        _decode.Vehicles[Vin] = new NhtsaVehicle { Make = "BMW", Model = "328i" };

        await GetAsync();

        Assert.Equal(["BMW 328i"], _http.Requests.Select(Query));
    }

    [Fact]
    public async Task Search_UnknownModel_DoesNotSearch()
    {
        _decode.Vehicles[Vin] = new NhtsaVehicle { Make = "BMW", ModelYear = "2013" };

        Assert.Empty(await GetAsync());
        Assert.Empty(_http.Requests);
    }

    [Fact]
    public async Task Filter_SkipsUnusableFiles()
    {
        _answer = _ => Json(Pages(
            Page("BMW Logo.png"),
            Page("BMW drawing.svg"),
            Page("BMW 328i Interior.jpg"),
            Page("Small.jpg", width: 399),
            Page("No license.jpg", license: null),
            Page("Animation.jpg", mime: "image/gif"),
            Page("Unsafe link.jpg", pageUrl: "javascript:alert(1)"),
            Page("Good.png", mime: "image/png", width: 400)));

        Assert.Equal("https://commons.test/Good.png", Assert.Single(await GetAsync()).PageUrl);
    }

    [Fact]
    public async Task Filter_KeepsTheFourBestMatches()
    {
        // The pages arrive in reverse order; "index" holds the rank.
        _answer = _ => Json(Pages(Enumerable.Range(1, 6).Reverse()
            .Select(i => Page($"{i}.jpg", index: i)).ToArray()));

        Assert.Equal(
            ["1.jpg", "2.jpg", "3.jpg", "4.jpg"],
            (await GetAsync()).Select(photo => photo.PageUrl.Split('/')[^1]));
    }

    [Theory]
    [InlineData("<a href=\"//x\" title=\"User:OSX\">OSX</a>", "OSX")]
    [InlineData("<a href=\"//x\">Joe &amp; Ann</a>\n from <b>Lansing</b>", "Joe & Ann from Lansing")]
    [InlineData("<span></span>", "Unknown author")]
    [InlineData(null, "Unknown author")]
    public async Task Author_IsPlainText(string? artist, string expected)
    {
        _answer = _ => Json(Pages(Page("a.jpg", artist: artist)));

        var photo = Assert.Single(await GetAsync());
        Assert.Equal(expected, photo.Author);
        Assert.Equal("CC BY-SA 4.0", photo.License);
    }

    [Fact]
    public async Task Author_IsCutTo80Characters()
    {
        _answer = _ => Json(Pages(Page("a.jpg", artist: new string('x', 200))));

        Assert.Equal(80, Assert.Single(await GetAsync()).Author.Length);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, Busy)]
    public async Task Error_ReturnsEmptyList(HttpStatusCode status, string body)
    {
        _answer = _ => Json(body, status);

        Assert.Empty(await GetAsync());
    }

    [Fact]
    public async Task TooBusy_RepeatsTheSameQuery()
    {
        _answer = _ => _http.Requests.Count < 3 ? Json(Busy) : Json(Pages(Page("a.jpg")));

        Assert.Single(await GetAsync());
        Assert.Equal(["2013 BMW 328i", "2013 BMW 328i", "2013 BMW 328i"], _http.Requests.Select(Query));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, Busy, 9)]
    [InlineData(HttpStatusCode.TooManyRequests, "", 9)]
    [InlineData(HttpStatusCode.Forbidden, "", 3)]
    public async Task Failure_IsRepeatedOnlyWhenTemporary(HttpStatusCode status, string body, int expectedRequests)
    {
        _answer = _ => Json(body, status);

        Assert.Empty(await GetAsync());
        Assert.Equal(expectedRequests, _http.Requests.Count);
    }

    [Fact]
    public async Task NetworkFailure_ReturnsEmptyList()
    {
        _answer = _ => throw new HttpRequestException("no network");

        Assert.Empty(await GetAsync());
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 3)]
    public async Task SecondCall_UsesTheCache(bool found, int expectedRequests)
    {
        if (found) _answer = _ => Json(Pages(Page("a.jpg")));

        await GetAsync();
        await GetAsync();

        Assert.Equal(expectedRequests, _http.Requests.Count);
        Assert.Equal(1, _decode.Calls);
    }

    [Fact]
    public async Task Photos_AreNotSavedAsASearch()
    {
        await GetAsync();

        Assert.Empty(_db.VinSearches);
    }

    [Fact]
    public async Task InvalidVin_ReturnsInvalid()
    {
        Assert.Equal(ServiceStatus.Invalid, (await _service.GetPhotosAsync("123")).Status);
        Assert.Empty(_http.Requests);
    }

    private async Task<IReadOnlyList<CarPhotoDto>> GetAsync()
    {
        var result = await _service.GetPhotosAsync(Vin);
        Assert.Equal(ServiceStatus.Ok, result.Status);
        return result.Value!;
    }

    private static string Query(Uri uri) => QueryHelpers.ParseQuery(uri.Query)["gsrsearch"].ToString();

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body) };

    private static string Pages(params object[] pages) => JsonSerializer.Serialize(new
    {
        query = new { pages = pages.Select((page, i) => (page, i)).ToDictionary(x => $"{x.i}", x => x.page) }
    });

    private static object Page(
        string title, int index = 1, string mime = "image/jpeg", int width = 800,
        string? license = "CC BY-SA 4.0", string? artist = "Someone", string? pageUrl = null)
    {
        var metadata = new Dictionary<string, object>();
        if (license is not null) metadata["LicenseShortName"] = new { value = license };
        if (artist is not null) metadata["Artist"] = new { value = artist };

        return new
        {
            title = "File:" + title,
            index,
            imageinfo = new[]
            {
                new
                {
                    mime,
                    thumburl = "https://thumb.test/" + title,
                    thumbwidth = width,
                    descriptionurl = pageUrl ?? "https://commons.test/" + title,
                    extmetadata = metadata
                }
            }
        };
    }
}
