using MedicalRecords.Domain.Entities;

namespace MedicalRecords.Application.Prescriptions;

public sealed class PrescriptionBuilder(Guid doctorUserId, Guid patientUserId, DateTime createdAtUtc)
{
    private readonly List<CreatePrescriptionItemRequest> _medications = [];
    private string? _diagnosis;
    private string? _generalNotes;
    private DateTime? _validUntilUtc;

    public PrescriptionBuilder WithDetails(string? diagnosis, string? generalNotes, DateTime? validUntilUtc)
    {
        _diagnosis = diagnosis?.Trim();
        _generalNotes = generalNotes?.Trim();
        _validUntilUtc = validUntilUtc;
        return this;
    }

    public PrescriptionBuilder AddMedication(CreatePrescriptionItemRequest medication)
    {
        if (!string.IsNullOrWhiteSpace(medication.MedicationName))
        {
            _medications.Add(medication);
        }
        return this;
    }

    public Prescription Build()
    {
        if (_medications.Count == 0)
            throw new InvalidOperationException("Prescripția trebuie să conțină cel puțin un medicament.");

        var draft = new Prescription
        {
            Id = Guid.NewGuid(),
            DoctorUserId = doctorUserId,
            PatientUserId = patientUserId,
            CreatedAtUtc = createdAtUtc,
            Status = "Draft",
            Diagnosis = _diagnosis,
            GeneralNotes = _generalNotes,
            ValidUntilUtc = _validUntilUtc
        };

        foreach (var medication in _medications)
        {
            draft.Items.Add(new PrescriptionItem
            {
                Id = Guid.NewGuid(),
                PrescriptionId = draft.Id,
                Prescription = draft,
                MedicationName = medication.MedicationName.Trim(),
                Form = medication.Form?.Trim(),
                Dosage = medication.Dosage?.Trim(),
                Frequency = medication.Frequency?.Trim(),
                DurationDays = medication.DurationDays,
                Quantity = medication.Quantity,
                Instructions = medication.Instructions?.Trim(),
                Warnings = medication.Warnings?.Trim()
            });
        }

        return draft;
    }
}
