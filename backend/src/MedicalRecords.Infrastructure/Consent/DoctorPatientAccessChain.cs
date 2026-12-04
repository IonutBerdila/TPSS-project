using MedicalRecords.Application.Admin;
using MedicalRecords.Application.Consent;

namespace MedicalRecords.Infrastructure.Consent;

/// <summary>Checks the doctor's approval before asking for the patient's consent.</summary>
public sealed class DoctorPatientAccessChain(IApprovalGuard approval, IConsentService consent) : IDoctorPatientAccess
{
    private readonly AccessCheck _first = new DoctorApprovalCheck(approval, new PatientConsentCheck(consent));

    public Task EnsureAsync(Guid doctorUserId, Guid patientUserId) =>
        _first.EnsureAsync(new AccessRequest(doctorUserId, patientUserId));

    private readonly record struct AccessRequest(Guid DoctorUserId, Guid PatientUserId);

    private abstract class AccessCheck(AccessCheck? next)
    {
        public async Task EnsureAsync(AccessRequest request)
        {
            await ValidateAsync(request);
            if (next is not null)
                await next.EnsureAsync(request);
        }

        protected abstract Task ValidateAsync(AccessRequest request);
    }

    private sealed class DoctorApprovalCheck(IApprovalGuard approval, AccessCheck next) : AccessCheck(next)
    {
        protected override Task ValidateAsync(AccessRequest request) =>
            approval.EnsureApprovedAsync(request.DoctorUserId, "Doctor");
    }

    private sealed class PatientConsentCheck(IConsentService consent) : AccessCheck(null)
    {
        protected override async Task ValidateAsync(AccessRequest request)
        {
            if (!await consent.HasActiveAccessAsync(request.PatientUserId, request.DoctorUserId))
                throw new ConsentDeniedException();
        }
    }
}
