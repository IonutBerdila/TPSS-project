using MedicalRecords.Application.AiSummary;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MedicalRecords.Infrastructure.AiSummary;

public abstract class AiCompletionClientFactory(AiCompletionProvider provider, ILoggerFactory loggerFactory)
{
    public IAiCompletionClient Create() =>
        new TimedAiCompletionClient(
            CreateClient(),
            provider,
            loggerFactory.CreateLogger<TimedAiCompletionClient>());

    protected abstract IAiCompletionClient CreateClient();
}

public sealed class OpenAiCompletionClientFactory(
    HttpClient http,
    IOptions<AiSummaryOptions> options,
    ILoggerFactory loggerFactory) : AiCompletionClientFactory(AiCompletionProvider.OpenAi, loggerFactory)
{
    protected override IAiCompletionClient CreateClient() =>
        new OpenAiCompletionAdapter(new OpenAiChatCompletionsTransport(http, options.Value));
}

public sealed class DemoAiCompletionClientFactory(ILoggerFactory loggerFactory)
    : AiCompletionClientFactory(AiCompletionProvider.Demo, loggerFactory)
{
    protected override IAiCompletionClient CreateClient() => new DemoAiCompletionClient();
}
