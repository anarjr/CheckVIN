using System.Text.Json;
using VinLookup.API.Interfaces;

namespace VinLookup.API.Services.Nhtsa;

public class NhtsaDecodeClient(HttpClient http, ILogger<NhtsaDecodeClient> logger) : INhtsaDecodeClient
{
    public async Task<NhtsaVehicle?> DecodeAsync(string vin, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await http.GetAsync(
                $"api/vehicles/DecodeVinValues/{Uri.EscapeDataString(vin)}?format=json", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("NHTSA decode returned status {StatusCode}", (int)response.StatusCode);
                return null;
            }

            var body = await response.Content.ReadFromJsonAsync<NhtsaDecodeResponse>(cancellationToken);
            var vehicle = body?.Results?.FirstOrDefault();
            if (vehicle is null) logger.LogWarning("NHTSA decode returned no results element");
            return vehicle;
        }
        // Our own timeout ends up here; a cancellation requested by the caller is passed on.
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("NHTSA decode timed out");
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException
                                       or NotSupportedException or InvalidOperationException)
        {
            logger.LogWarning(ex, "NHTSA decode failed");
            return null;
        }
    }
}
