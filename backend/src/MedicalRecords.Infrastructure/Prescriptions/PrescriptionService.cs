using MedicalRecords.Application.Prescriptions;
using MedicalRecords.Domain.Entities;
using MedicalRecords.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using MedicalRecords.Application.Consent;

namespace MedicalRecords.Infrastructure.Prescriptions;

public class PrescriptionService : IPrescriptionService
{
    private readonly AppDbContext _db;
    private readonly IDoctorPatientAccess _doctorPatientAccess;

    public PrescriptionService(AppDbContext db, IDoctorPatientAccess doctorPatientAccess)
    {
        _db = db;
        _doctorPatientAccess = doctorPatientAccess;
    }

    public async Task<IReadOnlyList<PrescriptionDto>> GetMyPrescriptionsAsync(Guid patientUserId)
    {
        var list = await _db.Prescriptions
            .AsNoTracking()
            .Include(p => p.Items)
            .Where(p => p.PatientUserId == patientUserId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync();
        return await MapToDtosAsync(list);
    }

    public async Task<IReadOnlyList<PrescriptionDto>> GetPrescriptionsForPatientAsync(Guid doctorUserId, Guid patientUserId)
    {
        await _doctorPatientAccess.EnsureAsync(doctorUserId, patientUserId);

        var list = await _db.Prescriptions
            .AsNoTracking()
            .Include(p => p.Items)
            .Where(p => p.PatientUserId == patientUserId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync();
        return await MapToDtosAsync(list);
    }

    public async Task<PrescriptionDto> CreatePrescriptionForPatientAsync(Guid doctorUserId, Guid patientUserId, CreatePrescriptionRequest req)
    {
        await _doctorPatientAccess.EnsureAsync(doctorUserId, patientUserId);

        var builder = new PrescriptionBuilder(doctorUserId, patientUserId, DateTime.UtcNow)
            .WithDetails(req.Diagnosis, req.GeneralNotes, req.ValidUntilUtc);

        foreach (var medication in req.Items)
        {
            builder.AddMedication(medication);
        }

        var prescription = builder.Build();
        if (req.Status?.Trim() != "Draft")
            prescription.Issue();

        return await SaveNewPrescriptionAsync(prescription);
    }

    public async Task<PrescriptionDto> DuplicateDraftAsync(Guid doctorUserId, Guid patientUserId, Guid prescriptionId)
    {
        await _doctorPatientAccess.EnsureAsync(doctorUserId, patientUserId);

        var source = await _db.Prescriptions
            .AsNoTracking()
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId
                && p.PatientUserId == patientUserId
                && p.DoctorUserId == doctorUserId);

        if (source == null)
            throw new KeyNotFoundException("Prescripția nu a fost găsită.");

        return await SaveNewPrescriptionAsync(source.DuplicateDraft(DateTime.UtcNow));
    }

    private async Task<PrescriptionDto> SaveNewPrescriptionAsync(Prescription prescription)
    {
        _db.Prescriptions.Add(prescription);
        await _db.SaveChangesAsync();

        var doctorName = await GetDoctorNameAsync(prescription.DoctorUserId);
        return ToDto(prescription, doctorName, null);
    }

    public async Task<PrescriptionDto> GetPrescriptionByIdForDoctorAsync(Guid doctorUserId, Guid patientUserId, Guid prescriptionId)
    {
        await _doctorPatientAccess.EnsureAsync(doctorUserId, patientUserId);

        var prescription = await _db.Prescriptions
            .AsNoTracking()
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId && p.PatientUserId == patientUserId);

        if (prescription == null)
            throw new KeyNotFoundException("Prescripția nu a fost găsită.");

        var doctorName = await GetDoctorNameAsync(doctorUserId);

        var pharmacyUserIds = prescription.Items.Where(i => i.DispensedByPharmacyUserId.HasValue).Select(i => i.DispensedByPharmacyUserId!.Value).Distinct().ToList();
        var pharmacyNames = pharmacyUserIds.Count > 0
            ? await _db.PharmacyProfiles.AsNoTracking().Where(ph => pharmacyUserIds.Contains(ph.UserId)).ToDictionaryAsync(ph => ph.UserId, ph => ph.PharmacyName)
            : new Dictionary<Guid, string>();

        return ToDto(prescription, doctorName, pharmacyNames);
    }

    public Task<PrescriptionDto> UpdateDraftAsync(Guid doctorUserId, Guid patientUserId, Guid prescriptionId, UpdatePrescriptionDraftRequest request) =>
        SaveDraftAsync(doctorUserId, patientUserId, prescriptionId, request, issue: false);

    public Task<PrescriptionDto> IssueDraftAsync(Guid doctorUserId, Guid patientUserId, Guid prescriptionId, UpdatePrescriptionDraftRequest request) =>
        SaveDraftAsync(doctorUserId, patientUserId, prescriptionId, request, issue: true);

    private async Task<PrescriptionDto> SaveDraftAsync(
        Guid doctorUserId, Guid patientUserId, Guid prescriptionId, UpdatePrescriptionDraftRequest request, bool issue)
    {
        await _doctorPatientAccess.EnsureAsync(doctorUserId, patientUserId);

        var prescription = await _db.Prescriptions
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId
                && p.PatientUserId == patientUserId
                && p.DoctorUserId == doctorUserId);

        if (prescription == null)
            throw new KeyNotFoundException("Prescripția nu a fost găsită.");

        if (issue)
            prescription.EnsureIssuableDraft();
        else
            prescription.EnsureEditableDraft();

        var incomingItems = (request.Items ?? Array.Empty<UpdatePrescriptionItemRequest>())
            .Where(item => !string.IsNullOrWhiteSpace(item.MedicationName))
            .ToList();

        if (incomingItems.Count == 0)
            throw new InvalidOperationException("Prescripția trebuie să conțină cel puțin un medicament.");

        prescription.Diagnosis = request.Diagnosis?.Trim();
        prescription.GeneralNotes = request.GeneralNotes?.Trim();
        prescription.ValidUntilUtc = request.ValidUntilUtc;

        var itemsById = prescription.Items.ToDictionary(item => item.Id);
        var keptItemIds = new HashSet<Guid>();

        foreach (var input in incomingItems)
        {
            if (!input.Id.HasValue || !itemsById.TryGetValue(input.Id.Value, out var item))
            {
                item = new PrescriptionItem
                {
                    Id = Guid.NewGuid(),
                    PrescriptionId = prescription.Id,
                    Prescription = prescription
                };
                prescription.Items.Add(item);
                _db.PrescriptionItems.Add(item);
            }

            item.MedicationName = input.MedicationName.Trim();
            item.Form = input.Form?.Trim();
            item.Dosage = input.Dosage?.Trim();
            item.Frequency = input.Frequency?.Trim();
            item.DurationDays = input.DurationDays;
            item.Quantity = input.Quantity;
            item.Instructions = input.Instructions?.Trim();
            item.Warnings = input.Warnings?.Trim();
            item.Status = "Pending";
            item.DispensedAtUtc = null;
            item.DispensedByPharmacyUserId = null;
            keptItemIds.Add(item.Id);
        }

        var removedItems = itemsById.Values.Where(item => !keptItemIds.Contains(item.Id)).ToList();
        foreach (var item in removedItems)
        {
            prescription.Items.Remove(item);
        }
        _db.PrescriptionItems.RemoveRange(removedItems);

        if (issue)
            prescription.Issue();

        await _db.SaveChangesAsync();

        var doctorName = await GetDoctorNameAsync(doctorUserId);
        return ToDto(prescription, doctorName, null);
    }

    public async Task DeleteDraftAsync(Guid doctorUserId, Guid patientUserId, Guid prescriptionId)
    {
        await _doctorPatientAccess.EnsureAsync(doctorUserId, patientUserId);

        var prescription = await _db.Prescriptions
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId && p.PatientUserId == patientUserId);

        if (prescription == null)
            throw new KeyNotFoundException("Prescripția nu a fost găsită.");

        prescription.EnsureDeletableDraft();

        _db.Prescriptions.Remove(prescription);
        await _db.SaveChangesAsync();
    }

    private Task<string?> GetDoctorNameAsync(Guid doctorUserId) =>
        _db.DoctorProfiles
            .AsNoTracking()
            .Where(doctor => doctor.UserId == doctorUserId)
            .Select(doctor => (string?)doctor.FullName)
            .FirstOrDefaultAsync();

    private async Task<IReadOnlyList<PrescriptionDto>> MapToDtosAsync(List<Prescription> list)
    {
        var doctorIds = list.Select(p => p.DoctorUserId).Distinct().ToList();
        var doctorNames = await _db.DoctorProfiles
            .AsNoTracking()
            .Where(d => doctorIds.Contains(d.UserId))
            .ToDictionaryAsync(d => d.UserId, d => d.FullName);

        var pharmacyUserIds = list.SelectMany(p => p.Items).Where(i => i.DispensedByPharmacyUserId.HasValue).Select(i => i.DispensedByPharmacyUserId!.Value).Distinct().ToList();
        var pharmacyNames = pharmacyUserIds.Count > 0
            ? await _db.PharmacyProfiles.AsNoTracking().Where(ph => pharmacyUserIds.Contains(ph.UserId)).ToDictionaryAsync(ph => ph.UserId, ph => ph.PharmacyName)
            : new Dictionary<Guid, string>();

        return list.Select(p => ToDto(p, doctorNames.GetValueOrDefault(p.DoctorUserId), pharmacyNames)).ToList();
    }

    private static PrescriptionDto ToDto(Prescription p, string? doctorFullName, IReadOnlyDictionary<Guid, string>? pharmacyNames)
    {
        pharmacyNames ??= new Dictionary<Guid, string>();
        return new PrescriptionDto
        {
            Id = p.Id,
            PatientUserId = p.PatientUserId,
            DoctorUserId = p.DoctorUserId,
            DoctorFullName = doctorFullName,
            DoctorInstitutionName = null,
            Diagnosis = p.Diagnosis,
            GeneralNotes = p.GeneralNotes,
            ValidUntilUtc = p.ValidUntilUtc,
            Status = p.Status,
            CreatedAtUtc = p.CreatedAtUtc,
            Items = p.Items.Select(i => new PrescriptionItemDto
            {
                Id = i.Id,
                MedicationName = i.MedicationName,
                Form = i.Form,
                Dosage = i.Dosage,
                Frequency = i.Frequency,
                DurationDays = i.DurationDays,
                Quantity = i.Quantity,
                Instructions = i.Instructions,
                Warnings = i.Warnings,
                Status = i.Status,
                DispensedAtUtc = i.DispensedAtUtc,
                DispensedByPharmacyUserId = i.DispensedByPharmacyUserId,
                DispensedByPharmacyName = i.DispensedByPharmacyUserId.HasValue && pharmacyNames.TryGetValue(i.DispensedByPharmacyUserId.Value, out var name) ? name : null
            }).ToList()
        };
    }
}
