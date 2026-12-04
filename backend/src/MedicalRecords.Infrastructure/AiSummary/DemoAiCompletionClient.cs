using MedicalRecords.Application.AiSummary;

namespace MedicalRecords.Infrastructure.AiSummary;

internal sealed class DemoAiCompletionClient : IAiCompletionClient
{
    private const string ClinicianSummary = """
        {
          "summary": "Mod demonstrativ. Acest rezultat fix ilustrează formatul rezumatului și nu analizează datele pacientului.",
          "attentionPoints": []
        }
        """;

    private const string PatientNavigation = """
        {
          "answer": "Mod demonstrativ. Acest răspuns fix ilustrează interfața. Din pagina Programări poți căuta un medic.",
          "detectedLanguage": "ro",
          "suggestedSpecialties": [],
          "clarificationQuestions": [],
          "shouldSeekUrgentCare": false
        }
        """;

    public string Model => AiSummaryOptions.DemoModel;

    public void EnsureConfigured() { }

    public Task<string> CompleteAsync(
        AiCompletionPurpose purpose,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(purpose switch
        {
            AiCompletionPurpose.ClinicianSummary => ClinicianSummary,
            AiCompletionPurpose.PatientNavigation => PatientNavigation,
            _ => throw new ArgumentOutOfRangeException(nameof(purpose))
        });
    }
}
