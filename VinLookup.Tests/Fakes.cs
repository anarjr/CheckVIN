using System.Net;
using VinLookup.API.Interfaces;
using VinLookup.API.Services.Nhtsa;

namespace VinLookup.Tests;

public class FakeDecodeClient : INhtsaDecodeClient
{
    public Dictionary<string, NhtsaVehicle> Vehicles { get; } = [];
    public int Calls { get; private set; }

    public Task<NhtsaVehicle?> DecodeAsync(string vin, CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(Vehicles.GetValueOrDefault(vin));
    }
}

public class FakeRecallClient : INhtsaRecallClient
{
    public IReadOnlyList<NhtsaRecall>? Recalls { get; set; } = [];
    public int Calls { get; private set; }

    public Task<IReadOnlyList<NhtsaRecall>?> GetRecallsAsync(
        string make, string model, int modelYear, CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(Recalls);
    }
}

public class StubHttpHandler(HttpStatusCode status, string body) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
}

/// <summary>Answers each request with the result of a function and records the URLs.</summary>
public class RecordingHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<Uri> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        return Task.FromResult(respond(request));
    }
}
