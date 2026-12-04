namespace MedicalRecords.Application.AiSummary;

/// <summary>
/// Contractul folosit de rezumatul medical și asistentul de navigare.
/// Returnează conținutul brut al răspunsului modelului.
/// </summary>
public interface IAiCompletionClient
{
    /// <summary>Identifică modelul în răspunsuri și în audit.</summary>
    string Model { get; }

    /// <summary>Verifică setările furnizorului înainte de încărcarea datelor.</summary>
    void EnsureConfigured();

    /// <summary>
    /// Trimite un prompt de sistem și unul de utilizator către model
    /// și returnează textul răspunsului.
    /// </summary>
    Task<string> CompleteAsync(
        AiCompletionPurpose purpose,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default);
}
