namespace MedicalRecords.Domain.Entities;

/// <summary>
/// Rețetă emisă de doctor pentru pacient. Poate conține mai multe medicamente (Items).
/// </summary>
public class Prescription
{
    public Guid Id { get; set; }
    public Guid PatientUserId { get; set; }
    public Guid DoctorUserId { get; set; }

    public string? Diagnosis { get; set; }
    public string? GeneralNotes { get; set; }
    public DateTime? ValidUntilUtc { get; set; }

    /// <summary>Draft, Active, Completed, Cancelled. Completed when all items are Dispensed.</summary>
    public string Status { get; set; } = "Active";

    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Medicamente (linii) din prescripție. Eliberarea se face per item.</summary>
    public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();

    // Legacy columns: kept for migration backfill and backward compatibility; new code uses Items.
    public string? MedicationName { get; set; }
    public string? Dosage { get; set; }
    public string? Instructions { get; set; }
    public DateTime? DispensedAtUtc { get; set; }
    public Guid? DispensedByPharmacyUserId { get; set; }

    public void EnsureEditableDraft() => PrescriptionState.For(Status).EnsureEditable(this);

    public void EnsureDeletableDraft() => PrescriptionState.For(Status).EnsureDeletable();

    public void EnsureIssuableDraft() => PrescriptionState.For(Status).EnsureIssuable(this);

    public void Issue() => PrescriptionState.For(Status).Issue(this);

    public void EnsureDispensable() => PrescriptionState.For(Status).EnsureDispensable();

    public void CompleteIfDispensed() => PrescriptionState.For(Status).CompleteIfDispensed(this);

    public Prescription DuplicateDraft(DateTime createdAtUtc)
    {
        PrescriptionState.For(Status).EnsureDuplicable(this);
        if (Items.Count == 0)
            throw new InvalidOperationException("Prescripția trebuie să conțină cel puțin un medicament.");

        var copy = new Prescription
        {
            Id = Guid.NewGuid(),
            PatientUserId = PatientUserId,
            DoctorUserId = DoctorUserId,
            Diagnosis = Diagnosis,
            GeneralNotes = GeneralNotes,
            ValidUntilUtc = ValidUntilUtc,
            CreatedAtUtc = createdAtUtc,
            Status = "Draft"
        };

        foreach (var item in Items)
        {
            copy.Items.Add(new PrescriptionItem
            {
                Id = Guid.NewGuid(),
                PrescriptionId = copy.Id,
                Prescription = copy,
                MedicationName = item.MedicationName,
                Form = item.Form,
                Dosage = item.Dosage,
                Frequency = item.Frequency,
                DurationDays = item.DurationDays,
                Quantity = item.Quantity,
                Instructions = item.Instructions,
                Warnings = item.Warnings
            });
        }

        return copy;
    }
}
