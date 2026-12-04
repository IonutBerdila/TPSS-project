using MedicalRecords.Application.AiSummary;

namespace MedicalRecords.Infrastructure.AiSummary;

/// <summary>Adaptează contractul de completări al aplicației la protocolul OpenAI.</summary>
internal sealed class OpenAiCompletionAdapter(OpenAiChatCompletionsTransport transport) : IAiCompletionClient
{
    public string Model => transport.Model;

    public void EnsureConfigured() => transport.EnsureConfigured();

    public async Task<string> CompleteAsync(
        AiCompletionPurpose purpose,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        var request = new OpenAiChatCompletionRequest(
            Model,
            Temperature: 0.2,
            ResponseFormat: new OpenAiResponseFormat("json_object"),
            Messages: [new("system", systemPrompt), new("user", userPrompt)]);

        var response = await transport.SendAsync(request, cancellationToken);
        if (response?.Choices is not { Count: > 0 } || response.Choices[0]?.Message is not { } message)
        {
            throw new AiSummaryUnavailableException("Răspuns invalid primit de la OpenAI.");
        }

        if (string.IsNullOrWhiteSpace(message.Content))
        {
            throw new AiSummaryUnavailableException("Răspuns gol primit de la OpenAI.");
        }

        return message.Content;
    }
}
