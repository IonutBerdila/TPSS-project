namespace MedicalRecords.Application.Consent;

public interface IDoctorPatientAccess
{
    Task EnsureAsync(Guid doctorUserId, Guid patientUserId);
}
