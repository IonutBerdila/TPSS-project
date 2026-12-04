using MedicalRecords.Application.Admin;
using MedicalRecords.Application.ShareToken;

namespace MedicalRecords.Application.Pharmacy;

public sealed class PharmacyFacade(
    IApprovalGuard approvalGuard,
    IShareTokenService shareTokens,
    IPharmacyService pharmacy)
{
    public async Task<IReadOnlyList<PharmacyPrescriptionDto>> VerifyAsync(Guid pharmacyUserId, string? token)
    {
        var verifiedToken = await RequireApprovedTokenAsync(pharmacyUserId, token);
        return await shareTokens.VerifyShareTokenAsync(pharmacyUserId, verifiedToken);
    }

    public async Task<PharmacyVerifyResponse> OpenSessionAsync(Guid pharmacyUserId, string? token)
    {
        var verifiedToken = await RequireApprovedTokenAsync(pharmacyUserId, token);
        return await shareTokens.VerifyShareTokenV2Async(pharmacyUserId, verifiedToken);
    }

    public async Task<IReadOnlyList<PharmacyPrescriptionDto>> DispenseAsync(
        Guid pharmacyUserId, Guid verificationId, IReadOnlyList<Guid>? prescriptionItemIds)
    {
        await approvalGuard.EnsureApprovedAsync(pharmacyUserId, "Pharmacy");

        if (prescriptionItemIds is null || prescriptionItemIds.Count == 0)
            throw new ArgumentException("Selectați cel puțin un medicament de eliberat.");

        return await pharmacy.DispensePrescriptionItemsAsync(pharmacyUserId, verificationId, prescriptionItemIds);
    }

    private async Task<string> RequireApprovedTokenAsync(Guid pharmacyUserId, string? token)
    {
        await approvalGuard.EnsureApprovedAsync(pharmacyUserId, "Pharmacy");

        if (token is null)
            throw new ArgumentException("Token lipsă.");

        return token.Trim();
    }
}
