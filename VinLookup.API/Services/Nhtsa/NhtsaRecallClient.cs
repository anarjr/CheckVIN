using System.Net;
using System.Text.Json;
using VinLookup.API.Interfaces;

namespace VinLookup.API.Services.Nhtsa;

public class NhtsaRecallClient(HttpClient http, ILogger<NhtsaRecallClient> logger) : INhtsaRecallClient
{
    public async Task<IReadOnlyList<NhtsaRecall>?> GetRecallsAsync(
        string make, string model, int modelYear, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await http.GetAsync(
                $"recalls/recallsByVehicle?make={Uri.EscapeDataString(make)}" +
                $"&model={Uri.EscapeDataString(model)}&modelYear={modelYear}", cancellationToken);

            // NHTSA answers "no recalls" with status 400 and a normal body whose results list is empty.
            // Any other non-success response is a real failure.
            var isBadRequest = response.StatusCode == HttpStatusCode.BadRequest;
            if (!response.IsSuccessStatusCode && !isBadRequest)
            {
                logger.LogWarning("NHTSA recalls returned status {StatusCode}", (int)response.StatusCode);
                return null;
            }

            var body = await response.Content.ReadFromJsonAsync<NhtsaRecallResponse>(cancellationToken);
            if (body?.Results is null || (isBadRequest && body.Results.Count > 0))
            {
                logger.LogWarning("NHTSA recalls returned an unexpected body with status {StatusCode}",
                    (int)response.StatusCode);
                return null;
            }

            return body.Results;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("NHTSA recalls timed out");
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException
                                       or NotSupportedException or InvalidOperationException)
        {
            logger.LogWarning(ex, "NHTSA recalls failed");
            return null;
        }
    }
}
