using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VinLookup.API.Common;
using VinLookup.API.Data;
using VinLookup.API.Entities;
using VinLookup.API.Services;
using VinLookup.API.Services.Nhtsa;

namespace VinLookup.Tests;

public sealed class VinServiceTests : IDisposable
{
    private const string VinA = "1HGCM82633A004352";
    private const string VinB = "1M8GDM9AXKP042788";

    private readonly FakeDecodeClient _decode = new();
    private readonly FakeRecallClient _recalls = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly AppDbContext _db = new(
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly VinService _service;

    public VinServiceTests() => _service = new VinService(_decode, _recalls, _cache, _db);

    public void Dispose()
    {
        _db.Dispose();
        _cache.Dispose();
    }

    [Fact]
    public async Task Decode_SecondCall_UsesCacheAndKeepsOneSearch()
    {
        _decode.Vehicles[VinA] = Accord();

        await _service.DecodeAsync(VinA);
        var second = await _service.DecodeAsync("1hg-cm82633a004352");

        Assert.Equal(ServiceStatus.Ok, second.Status);
        Assert.Equal(1, _decode.Calls);
        Assert.Equal(1, _recalls.Calls);
        Assert.Equal(1, await _db.VinSearches.CountAsync());
    }

    [Fact]
    public async Task Decode_RepeatedVin_UpdatesTheExistingSearch()
    {
        var old = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        _db.VinSearches.Add(new VinSearch { Vin = VinA, Make = "OLD", SearchedAt = old });
        await _db.SaveChangesAsync();
        _decode.Vehicles[VinA] = Accord();
        _recalls.Recalls = [new NhtsaRecall { CampaignNumber = "19V182000" }];

        await _service.DecodeAsync(VinA);

        var search = await _db.VinSearches.SingleAsync();
        Assert.Equal("HONDA", search.Make);
        Assert.Equal("Accord", search.Model);
        Assert.Equal(2003, search.ModelYear);
        Assert.Equal(1, search.RecallCount);
        Assert.True(search.SearchedAt > old);
    }

    [Fact]
    public async Task Decode_InvalidVin_ReturnsInvalidWithoutCallingClient()
    {
        var result = await _service.DecodeAsync("123");

        Assert.Equal(ServiceStatus.Invalid, result.Status);
        Assert.Equal(0, _decode.Calls);
    }

    [Fact]
    public async Task Decode_ClientReturnsNull_ReturnsUnavailable()
    {
        var result = await _service.DecodeAsync(VinA);

        Assert.Equal(ServiceStatus.Unavailable, result.Status);
        Assert.Equal(VinService.UnavailableMessage, result.Error);
        Assert.Empty(_db.VinSearches);
    }

    [Fact]
    public async Task Decode_NoMake_ReturnsNotFound()
    {
        _decode.Vehicles[VinA] = new NhtsaVehicle { Make = "" };

        Assert.Equal(ServiceStatus.NotFound, (await _service.DecodeAsync(VinA)).Status);
    }

    [Fact]
    public async Task Decode_YearUnknown_SkipsRecalls()
    {
        _decode.Vehicles[VinA] = new NhtsaVehicle { Make = "HONDA", Model = "Accord", ModelYear = "" };

        var result = await _service.DecodeAsync(VinA);

        Assert.Equal(0, _recalls.Calls);
        Assert.False(result.Value!.RecallsChecked);
        Assert.Contains("Model year", result.Value.MissingFields);
    }

    [Fact]
    public async Task Decode_RecallClientReturnsNull_RecallsNotChecked()
    {
        _decode.Vehicles[VinA] = Accord();
        _recalls.Recalls = null;

        Assert.False((await _service.DecodeAsync(VinA)).Value!.RecallsChecked);
    }

    [Fact]
    public async Task Decode_RecallDate_IsReadDayFirst()
    {
        _decode.Vehicles[VinA] = Accord();
        _recalls.Recalls = [new NhtsaRecall { CampaignNumber = "19V182000", ReportReceivedDate = "06/03/2019" }];

        var result = await _service.DecodeAsync(VinA);

        Assert.True(result.Value!.RecallsChecked);
        Assert.Equal(new DateOnly(2019, 3, 6), Assert.Single(result.Value.Recalls).ReportReceivedDate);
    }

    [Fact]
    public async Task Compare_MarksOnlyDifferentRows()
    {
        _decode.Vehicles[VinA] = Accord();
        _decode.Vehicles[VinB] = new NhtsaVehicle { Make = "HONDA", Model = "Civic", ModelYear = "2003", Trim = "LX" };

        var result = await _service.CompareAsync([VinA, VinB]);

        var rows = result.Value!.Rows.ToDictionary(r => r.Label);
        Assert.False(rows["Make"].IsDifferent);
        Assert.False(rows["Model year"].IsDifferent);
        Assert.True(rows["Model"].IsDifferent);
        Assert.Equal(["Accord", "Civic"], rows["Model"].Values);
        Assert.False(rows["Trim"].IsDifferent);
        Assert.Equal(["-", "LX"], rows["Trim"].Values);
        Assert.False(rows.ContainsKey("Doors"));
    }

    [Theory]
    [InlineData("LX", "EX", "", true)]
    [InlineData("LX", "", "EX", true)]
    [InlineData("LX", " lx ", "", false)]
    [InlineData("LX", "", "", false)]
    [InlineData("LX", "-", "LX", false)]
    public async Task Compare_ThreeVins_IgnoresUnknownValues(string a, string b, string c, bool expected)
    {
        const string vinC = "11111111111111111";
        _decode.Vehicles[VinA] = new NhtsaVehicle { Make = "HONDA", Trim = a };
        _decode.Vehicles[VinB] = new NhtsaVehicle { Make = "HONDA", Trim = b };
        _decode.Vehicles[vinC] = new NhtsaVehicle { Make = "HONDA", Trim = c };

        var result = await _service.CompareAsync([VinA, VinB, vinC]);

        Assert.Equal(expected, result.Value!.Rows.Single(r => r.Label == "Trim").IsDifferent);
    }

    [Theory]
    [InlineData(VinA)]
    [InlineData(VinA, "1hg-cm82633a004352")]
    [InlineData(VinA, "123")]
    [InlineData(VinA, VinB, "11111111111111111", "1HGCM82643A004352")]
    public async Task Compare_InvalidRequest_ReturnsInvalid(params string[] vins)
    {
        Assert.Equal(ServiceStatus.Invalid, (await _service.CompareAsync(vins)).Status);
        Assert.Equal(0, _decode.Calls);
    }

    private static NhtsaVehicle Accord() => new() { Make = "HONDA", Model = "Accord", ModelYear = "2003" };
}
