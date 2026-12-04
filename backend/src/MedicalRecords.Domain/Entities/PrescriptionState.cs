namespace MedicalRecords.Domain.Entities;

internal abstract class PrescriptionState
{
    private static readonly PrescriptionState Draft = new DraftState();
    private static readonly PrescriptionState Active = new ActiveState();
    private static readonly PrescriptionState Closed = new ClosedState();

    internal static PrescriptionState For(string status) => status switch
    {
        "Draft" => Draft,
        "Active" => Active,
        _ => Closed
    };

    internal virtual void EnsureEditable(Prescription prescription) =>
        throw new PrescriptionLifecycleException("Doar prescripțiile cu status Draft pot fi editate.");

    internal virtual void EnsureDeletable() =>
        throw new PrescriptionLifecycleException("Doar prescripțiile cu status Draft pot fi șterse.");

    internal virtual void EnsureDuplicable(Prescription prescription) =>
        throw new PrescriptionLifecycleException("Doar prescripțiile cu status Draft pot fi duplicate.");

    internal virtual void EnsureIssuable(Prescription prescription) =>
        throw new PrescriptionLifecycleException("Doar prescripțiile cu status Draft pot fi emise.");

    internal virtual void Issue(Prescription prescription) => EnsureIssuable(prescription);

    internal virtual void EnsureDispensable() =>
        throw new PrescriptionLifecycleException("Doar prescripțiile active pot fi eliberate.");

    internal virtual void CompleteIfDispensed(Prescription prescription) { }

    private sealed class DraftState : PrescriptionState
    {
        internal override void EnsureEditable(Prescription prescription) =>
            EnsureUnfilled(prescription, "Nu se poate edita o prescripție care conține medicamente deja eliberate.");

        internal override void EnsureDeletable() { }

        internal override void EnsureDuplicable(Prescription prescription) =>
            EnsureUnfilled(prescription, "Nu se poate duplica o ciornă care conține medicamente deja eliberate.");

        internal override void EnsureIssuable(Prescription prescription) =>
            EnsureUnfilled(prescription, "Nu se poate emite o prescripție care conține medicamente deja eliberate.");

        internal override void Issue(Prescription prescription)
        {
            EnsureIssuable(prescription);
            if (prescription.Items.Count == 0)
                throw new PrescriptionLifecycleException("Prescripția trebuie să conțină cel puțin un medicament.");

            prescription.Status = "Active";
        }

        private static void EnsureUnfilled(Prescription prescription, string message)
        {
            if (prescription.Items.Any(item => item.Status == "Dispensed"
                || item.DispensedAtUtc.HasValue
                || item.DispensedByPharmacyUserId.HasValue))
            {
                throw new PrescriptionLifecycleException(message);
            }
        }
    }

    private sealed class ActiveState : PrescriptionState
    {
        internal override void EnsureDispensable() { }

        internal override void CompleteIfDispensed(Prescription prescription)
        {
            if (prescription.Items.Count > 0 &&
                prescription.Items.All(item => item.Status is "Dispensed" or "Cancelled"))
            {
                prescription.Status = "Completed";
            }
        }
    }

    private sealed class ClosedState : PrescriptionState { }
}

public sealed class PrescriptionLifecycleException(string message) : InvalidOperationException(message);
