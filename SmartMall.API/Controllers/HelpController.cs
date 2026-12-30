
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace SmartMall.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HelpController : ControllerBase
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<HelpController> _logger;

    public HelpController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<HelpController> logger)
    {
        _httpClient = httpClientFactory.CreateClient();
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("ask")]
    public async Task<IActionResult> AskQuestion(
        [FromBody] HelpRequest? request,
        CancellationToken cancellationToken)
    {
        if (request == null ||
            string.IsNullOrWhiteSpace(request.Question))
        {
            return BadRequest(new
            {
                message = "Please enter a question."
            });
        }

        string? baseUrl = _configuration["AIService:BaseUrl"];

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            _logger.LogError("AIService:BaseUrl is not configured.");

            return StatusCode(503, new
            {
                message = "AI service is not configured."
            });
        }

        string endpoint = $"{baseUrl.TrimEnd('/')}/api/ask";

        try
        {
            var aiRequest = new HelpRequest
            {
                Question = request.Question.Trim()
            };

            using var response = await _httpClient.PostAsJsonAsync(
                endpoint,
                aiRequest,
                cancellationToken
            );

            if (!response.IsSuccessStatusCode)
            {
                string errorContent =
                    await response.Content.ReadAsStringAsync(
                        cancellationToken);

                _logger.LogWarning(
                    "AI service returned status {StatusCode}. Response: {Response}",
                    (int)response.StatusCode,
                    errorContent);

                return StatusCode(502, new
                {
                    message = "The AI service could not process your question."
                });
            }

            // Read the Python response as JSON.
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken
            );

            JsonElement root = document.RootElement;

            // Read question.
            string returnedQuestion = request.Question;

            if (root.TryGetProperty("question", out JsonElement questionElement) &&
                questionElement.ValueKind == JsonValueKind.String)
            {
                returnedQuestion = questionElement.GetString() ?? request.Question;
            }

            // Read answer. Python may return either a string or an array.
            string answer = string.Empty;

            if (root.TryGetProperty("answer", out JsonElement answerElement))
            {
                if (answerElement.ValueKind == JsonValueKind.String)
                {
                    answer = answerElement.GetString() ?? string.Empty;
                }
                else if (answerElement.ValueKind == JsonValueKind.Array)
                {
                    var textParts = new List<string>();

                    foreach (JsonElement item in answerElement.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.Object &&
                            item.TryGetProperty("type", out JsonElement typeElement) &&
                            typeElement.GetString() == "text" &&
                            item.TryGetProperty("text", out JsonElement textElement) &&
                            textElement.ValueKind == JsonValueKind.String)
                        {
                            string? text = textElement.GetString();

                            if (!string.IsNullOrWhiteSpace(text))
                            {
                                textParts.Add(text);
                            }
                        }
                    }

                    answer = string.Join("\n", textParts);
                }
            }

            if (string.IsNullOrWhiteSpace(answer))
            {
                _logger.LogWarning(
                    "AI service returned an empty or unsupported answer.");

                return StatusCode(502, new
                {
                    message = "The AI service returned an invalid response."
                });
            }

            // Return a normalized response to the kiosk frontend.
            var result = new HelpResponse
            {
                Question = returnedQuestion,
                Answer = answer
            };

            return Ok(result);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "AI service request timed out.");

            return StatusCode(504, new
            {
                message = "The AI service took too long to respond. Please try again."
            });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Could not connect to AI service.");

            return StatusCode(503, new
            {
                message = "AI service is currently unavailable."
            });
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Could not deserialize AI service response.");

            return StatusCode(502, new
            {
                message = "Invalid response received from AI service."
            });
        }
    }
}

public class HelpRequest
{
    public string Question { get; set; } = string.Empty;
}

public class HelpResponse
{
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
}
