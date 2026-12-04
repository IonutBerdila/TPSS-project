using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MedicalRecords.Application.AiSummary;

namespace MedicalRecords.Infrastructure.AiSummary;

internal sealed class OpenAiChatCompletionsTransport(HttpClient http, AiSummaryOptions options)
{
    private const string DefaultEndpoint = "https://api.openai.com/v1/chat/completions";

    public string Model => options.ResolvedOpenAiModel;

    public void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new AiSummaryUnavailableException("Cheia API OpenAI nu este configurată.");
        }
    }

    public async Task<OpenAiChatCompletionResponse?> SendAsync(
        OpenAiChatCompletionRequest payload,
        CancellationToken cancellationToken)
    {
        EnsureConfigured();

        var endpoint = string.IsNullOrWhiteSpace(options.Endpoint) ? DefaultEndpoint : options.Endpoint;
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds <= 0 ? 60 : options.TimeoutSeconds));

        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                throw new AiSummaryUnavailableException(
                    $"Serviciul OpenAI a returnat o eroare ({(int)response.StatusCode}).");
            }

            return await response.Content.ReadFromJsonAsync<OpenAiChatCompletionResponse>(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AiSummaryUnavailableException("Cererea către OpenAI a expirat (timeout).");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            throw new AiSummaryUnavailableException("Serviciul OpenAI nu a putut fi contactat.");
        }
        catch (JsonException)
        {
            throw new AiSummaryUnavailableException("Răspuns invalid primit de la OpenAI.");
        }
    }
}

internal sealed record OpenAiChatCompletionRequest(
    string Model,
    double Temperature,
    [property: JsonPropertyName("response_format")] OpenAiResponseFormat ResponseFormat,
    IReadOnlyList<OpenAiChatMessage> Messages);

internal sealed record OpenAiResponseFormat(string Type);

internal sealed record OpenAiChatMessage(string Role, string Content);

internal sealed record OpenAiChatCompletionResponse(IReadOnlyList<OpenAiChoice?>? Choices);

internal sealed record OpenAiChoice(OpenAiChoiceMessage? Message);

internal sealed record OpenAiChoiceMessage(string? Content);
