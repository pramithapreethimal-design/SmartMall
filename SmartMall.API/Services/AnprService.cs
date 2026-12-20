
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

    public async Task<(HttpStatusCode StatusCode, string Content)>
        FindCarAsync(
            string licensePlate,
            CancellationToken cancellationToken = default)
    {
        var request = new
        {
            licensePlate = licensePlate,
            timeoutSeconds = 60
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
}
