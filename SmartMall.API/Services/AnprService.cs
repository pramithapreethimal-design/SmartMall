
using System.Net;
using System.Net.Http.Json;

namespace SmartMall.API.Services;

public class AnprService
{
    private readonly HttpClient _httpClient;

    public AnprService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // Existing vehicle search method
    public async Task<(HttpStatusCode StatusCode, string Content)>
        FindCarAsync(
            string licensePlate,
            string cameraCode,
            int deviceIndex,
            string zone,
            CancellationToken cancellationToken = default)
    {
        var request = new
        {
            licensePlate,
            timeoutSeconds = 60,
            cameraId = cameraCode,
            deviceIndex,
            zone
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "find-car",
            request,
            cancellationToken
        );

        var content = await response.Content.ReadAsStringAsync(
            cancellationToken
        );

        return (response.StatusCode, content);
    }

    // New live camera streaming method
    public async Task<HttpResponseMessage> GetLiveStreamAsync(
        int deviceIndex,
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync(
            $"live-stream?deviceIndex={deviceIndex}",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken
        );

        return response;
    }
}