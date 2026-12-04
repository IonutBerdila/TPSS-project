using System.Diagnostics;
using MedicalRecords.Application.AiSummary;
using Microsoft.Extensions.Logging;

namespace MedicalRecords.Infrastructure.AiSummary;

/// <summary>Adaugă măsurători pentru orice client de completări AI.</summary>
internal sealed class TimedAiCompletionClient(
    IAiCompletionClient inner,
    AiCompletionProvider provider,
    ILogger<TimedAiCompletionClient> logger) : IAiCompletionClient
{
    public string Model => inner.Model;

    public void EnsureConfigured() => inner.EnsureConfigured();

    public async Task<string> CompleteAsync(
        AiCompletionPurpose purpose,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        var start = Stopwatch.GetTimestamp();
        var outcome = "failed";
        try
        {
            var response = await inner.CompleteAsync(purpose, systemPrompt, userPrompt, cancellationToken);
            outcome = "succeeded";
            return response;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            outcome = "canceled";
            throw;
        }
        finally
        {
            logger.LogInformation(
                "AI completion {Purpose} via {Provider} {Outcome} in {ElapsedMilliseconds:F0} ms.",
                purpose, provider, outcome, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }
}
