using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using VinLookup.API.Services.Nhtsa;

namespace VinLookup.Tests;

public class NhtsaRecallClientTests
{
    private const string Empty = """{"Count":0,"Message":"Results returned successfully","results":[]}""";
    private const string OneRecall = """{"Count":1,"results":[{"NHTSACampaignNumber":"19V182000"}]}""";

    [Fact]
    public async Task BadRequestWithEmptyResults_MeansNoRecalls()
    {
        var recalls = await GetAsync(HttpStatusCode.BadRequest, Empty);

        Assert.NotNull(recalls);
        Assert.Empty(recalls);
    }

    [Fact]
    public async Task Success_ReturnsRecalls()
    {
        var recalls = await GetAsync(HttpStatusCode.OK, OneRecall);

        Assert.Equal("19V182000", Assert.Single(recalls!).CampaignNumber);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, """{"message":"bad input"}""")]
    [InlineData(HttpStatusCode.BadRequest, "not json")]
    [InlineData(HttpStatusCode.BadRequest, OneRecall)]
    [InlineData(HttpStatusCode.NotFound, Empty)]
    [InlineData(HttpStatusCode.InternalServerError, Empty)]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task AnyOtherFailure_ReturnsNull(HttpStatusCode status, string body) =>
        Assert.Null(await GetAsync(status, body));

    private static Task<IReadOnlyList<NhtsaRecall>?> GetAsync(HttpStatusCode status, string body)
    {
        var http = new HttpClient(new StubHttpHandler(status, body)) { BaseAddress = new Uri("https://nhtsa.test/") };
        return new NhtsaRecallClient(http, NullLogger<NhtsaRecallClient>.Instance).GetRecallsAsync("HONDA", "S2000", 2008);
    }
}
