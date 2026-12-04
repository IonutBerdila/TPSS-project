using System.Text.Json;
using MedicalRecords.Application.Audit;
using MedicalRecords.Domain.Entities;
using MedicalRecords.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedicalRecords.Infrastructure.Appointments;

internal abstract class AppointmentTransition(AppDbContext db, IAuditService audit)
{
    protected AppDbContext Db { get; } = db;

    protected abstract string ActorRole { get; }
    protected abstract string AuditAction { get; }

    public async Task ExecuteAsync(Guid actorUserId, Guid appointmentId, CancellationToken ct)
    {
        var appointment = await LoadAuthorizedAppointmentAsync(actorUserId, appointmentId, ct);
        var nowUtc = DateTime.UtcNow;
        Apply(appointment, nowUtc);

        appointment.UpdatedAtUtc = nowUtc;
        await Db.SaveChangesAsync(ct);

        await audit.LogAsync(new AuditEventCreate
        {
            TimestampUtc = nowUtc,
            Action = AuditAction,
            ActorUserId = actorUserId,
            ActorRole = ActorRole,
            PatientUserId = appointment.PatientUserId,
            EntityType = nameof(Appointment),
            EntityId = appointment.Id,
            MetadataJson = CreateAuditMetadata()
        });
    }

    protected abstract Task<Appointment> LoadAuthorizedAppointmentAsync(
        Guid actorUserId, Guid appointmentId, CancellationToken ct);

    protected abstract void Apply(Appointment appointment, DateTime nowUtc);

    protected virtual string? CreateAuditMetadata() => null;

    protected async Task<Appointment> FindAppointmentAsync(Guid id, CancellationToken ct) =>
        await Db.Appointments.FirstOrDefaultAsync(appointment => appointment.Id == id, ct)
        ?? throw new InvalidOperationException("Programarea nu a fost găsită.");

    protected static void SetCancellation(
        Appointment appointment, string status, string? reason, DateTime nowUtc)
    {
        appointment.Status = status;
        appointment.CancelledAtUtc = nowUtc;
        appointment.CancellationReason = reason;
    }
}

internal sealed class CancelByPatientTransition(AppDbContext db, IAuditService audit, string? reason)
    : AppointmentTransition(db, audit)
{
    protected override string ActorRole => "Patient";
    protected override string AuditAction => "APPOINTMENT_CANCELLED_BY_PATIENT";

    protected override async Task<Appointment> LoadAuthorizedAppointmentAsync(
        Guid actorUserId, Guid appointmentId, CancellationToken ct)
    {
        var appointment = await FindAppointmentAsync(appointmentId, ct);
        if (appointment.PatientUserId != actorUserId)
        {
            throw new InvalidOperationException("Nu poți anula o programare care nu îți aparține.");
        }

        return appointment;
    }

    protected override void Apply(Appointment appointment, DateTime nowUtc)
    {
        if (appointment.Status != "Confirmed")
        {
            throw new InvalidOperationException("Doar programările confirmate pot fi anulate de pacient.");
        }

        var startLocal = appointment.AppointmentDate.ToDateTime(TimeOnly.FromTimeSpan(appointment.StartTime));
        if (startLocal <= DateTime.Now)
        {
            throw new InvalidOperationException("Nu poți anula o programare din trecut.");
        }

        SetCancellation(appointment, "CancelledByPatient", reason, nowUtc);
    }

    protected override string CreateAuditMetadata() => JsonSerializer.Serialize(new { reason });
}

internal abstract class DoctorAppointmentTransition(AppDbContext db, IAuditService audit)
    : AppointmentTransition(db, audit)
{
    protected sealed override string ActorRole => "Doctor";

    protected sealed override async Task<Appointment> LoadAuthorizedAppointmentAsync(
        Guid actorUserId, Guid appointmentId, CancellationToken ct)
    {
        var doctor = await Db.DoctorProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == actorUserId, ct)
                     ?? throw new InvalidOperationException("Profilul doctorului nu a fost găsit.");

        var institutionIds = await Db.DoctorInstitutions.AsNoTracking()
            .Where(di => di.DoctorProfileId == doctor.Id && di.IsActive)
            .Select(di => di.Id)
            .ToListAsync(ct);

        var appointment = await FindAppointmentAsync(appointmentId, ct);
        if (!institutionIds.Contains(appointment.DoctorInstitutionId))
        {
            throw new InvalidOperationException("Nu poți modifica o programare care nu îți aparține.");
        }

        return appointment;
    }
}

internal sealed class CompleteByDoctorTransition(AppDbContext db, IAuditService audit)
    : DoctorAppointmentTransition(db, audit)
{
    protected override string AuditAction => "APPOINTMENT_COMPLETED_BY_DOCTOR";

    protected override void Apply(Appointment appointment, DateTime nowUtc)
    {
        if (appointment.Status != "Confirmed")
        {
            throw new InvalidOperationException("Doar programările confirmate pot fi marcate ca finalizate.");
        }

        appointment.Status = "Completed";
    }
}

internal sealed class CancelByDoctorTransition(AppDbContext db, IAuditService audit, string? reason)
    : DoctorAppointmentTransition(db, audit)
{
    protected override string AuditAction => "APPOINTMENT_CANCELLED_BY_DOCTOR";

    protected override void Apply(Appointment appointment, DateTime nowUtc)
    {
        if (appointment.Status == "Completed")
        {
            throw new InvalidOperationException("Nu poți anula o programare deja finalizată.");
        }

        if (appointment.Status is "CancelledByPatient" or "CancelledByDoctor")
        {
            throw new InvalidOperationException("Programarea este deja anulată.");
        }

        SetCancellation(appointment, "CancelledByDoctor", reason, nowUtc);
    }

    protected override string CreateAuditMetadata() => JsonSerializer.Serialize(new { reason });
}
