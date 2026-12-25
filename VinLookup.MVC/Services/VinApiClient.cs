using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using VinLookup.MVC.Models;

namespace VinLookup.MVC.Services;

public class VinApiClient(HttpClient http, ILogger<VinApiClient> logger) : IVinApiClient
{
    private const string InvalidVinMessage =
        "A VIN must have exactly 17 characters: digits and letters, without I, O and Q.";
    private const string NotRunningMessage = "The API is not running.";
    private const string UnreachableMessage = "The VIN service cannot be reached, try again later.";
    private const string TimeoutMessage = "The VIN service took too long to answer, try again later.";
    private const string UnexpectedAnswerMessage = "The VIN service sent an unexpected answer.";
    private const string UnavailableMessage = "The VIN service is unavailable, try again later.";
    private const string ServerErrorMessage = "Something went wrong on the server.";

    public Task<ApiResult<VinResult>> DecodeAsync(string? vin, CancellationToken cancellationToken = default) =>
        IsSafePathSegment(vin)
            ? GetJsonAsync<VinResult>($"api/vin/{Uri.EscapeDataString(vin!)}", cancellationToken)
            : Task.FromResult(ApiResult<VinResult>.Fail(InvalidVinMessage));

    public Task<ApiResult<Stream>> GetPdfAsync(string? vin, CancellationToken cancellationToken = default) =>
        IsSafePathSegment(vin)
            ? SendAsync(
                new HttpRequestMessage(HttpMethod.Get, $"api/vin/{Uri.EscapeDataString(vin!)}/pdf"),
                async response =>
                {
                    // Buffered, so the response can be disposed before the view layer sends the file.
                    var buffer = new MemoryStream();
                    await response.Content.CopyToAsync(buffer, cancellationToken);
                    buffer.Position = 0;
                    return (Stream)buffer;
                },
                cancellationToken)
            : Task.FromResult(ApiResult<Stream>.Fail(InvalidVinMessage));

    public Task<ApiResult<List<CarPhoto>>> GetPhotosAsync(
        string? vin, CancellationToken cancellationToken = default) =>
        IsSafePathSegment(vin)
            ? GetJsonAsync<List<CarPhoto>>($"api/vin/{Uri.EscapeDataString(vin!)}/photos", cancellationToken)
            : Task.FromResult(ApiResult<List<CarPhoto>>.Fail(InvalidVinMessage));

    public Task<ApiResult<CompareResult>> CompareAsync(
        IEnumerable<string> vins, CancellationToken cancellationToken = default) =>
        SendAsync(
            new HttpRequestMessage(HttpMethod.Post, "api/vin/compare") { Content = JsonContent.Create(new { vins }) },
            response => response.Content.ReadFromJsonAsync<CompareResult>(cancellationToken),
            cancellationToken);

    public Task<ApiResult<List<VinSearch>>> GetHistoryAsync(int count, CancellationToken cancellationToken = default) =>
        GetJsonAsync<List<VinSearch>>($"api/vin/history?count={count}", cancellationToken);

    public async Task<string?> DeleteHistoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync(
            new HttpRequestMessage(HttpMethod.Delete, $"api/vin/history/{id}"),
            _ => Task.FromResult<string?>(string.Empty),
            cancellationToken);
        return result.Error;
    }

    private Task<ApiResult<T>> GetJsonAsync<T>(string url, CancellationToken cancellationToken) where T : class =>
        SendAsync(
            new HttpRequestMessage(HttpMethod.Get, url),
            response => response.Content.ReadFromJsonAsync<T>(cancellationToken),
            cancellationToken);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpRequestMessage request, Func<HttpResponseMessage, Task<T?>> read, CancellationToken cancellationToken)
        where T : class
    {
        using (request)
        {
            try
            {
                using var response = await http.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return ApiResult<T>.Fail(await ReadErrorAsync(response, cancellationToken));

                var value = await read(response);
                return value is null ? ApiResult<T>.Fail(UnexpectedAnswerMessage) : ApiResult<T>.Ok(value);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("VinLookup.API timed out");
                return ApiResult<T>.Fail(TimeoutMessage);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                logger.LogWarning(ex, "VinLookup.API sent an unexpected body");
                return ApiResult<T>.Fail(UnexpectedAnswerMessage);
            }
            catch (HttpRequestException ex) when (ex.InnerException is SocketException
                                                  { SocketErrorCode: SocketError.ConnectionRefused })
            {
                logger.LogWarning(ex, "VinLookup.API refused the connection");
                return ApiResult<T>.Fail(NotRunningMessage);
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException)
            {
                logger.LogWarning(ex, "VinLookup.API call failed");
                return ApiResult<T>.Fail(UnreachableMessage);
            }
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        // The detail of a 500 is a stack trace in Development, so only expected errors are shown as they are.
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound
            or HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
        {
            try
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
                if (!string.IsNullOrWhiteSpace(problem?.Detail)) return problem.Detail;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                // Not a ProblemDetails body; use the generic text below.
            }
        }

        return response.StatusCode switch
        {
            HttpStatusCode.BadRequest => "The request is not valid.",
            HttpStatusCode.NotFound => "Nothing was found.",
            HttpStatusCode.TooManyRequests => "Too many requests, wait a minute and try again.",
            HttpStatusCode.ServiceUnavailable => UnavailableMessage,
            _ => ServerErrorMessage
        };
    }

    // The API validates the VIN. This only keeps text such as "history" or ".." from reaching another endpoint.
    private static bool IsSafePathSegment(string? vin) =>
        vin is not null
        && vin.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-')
        && vin.Count(char.IsAsciiLetterOrDigit) == 17;
}
