using System.Collections;
using MedicalRecords.Domain.Entities;

namespace MedicalRecords.Infrastructure.Appointments;

internal readonly record struct AppointmentSlot(DateOnly Date, TimeSpan StartTime, TimeSpan EndTime)
{
    public bool Overlaps(Appointment appointment) =>
        appointment.StartTime < EndTime && StartTime < appointment.EndTime;
}

internal interface IAppointmentSlotPolicy
{
    bool CanOffer(AppointmentSlot slot, IReadOnlyList<Appointment> confirmedAppointments);
}

// The directory indicates whether the day's schedule has any unoccupied time.
internal sealed class DirectorySlotPolicy : IAppointmentSlotPolicy
{
    public bool CanOffer(AppointmentSlot slot, IReadOnlyList<Appointment> confirmedAppointments) =>
        !confirmedAppointments.Any(slot.Overlaps);
}

// The booking screen offers only free slots whose start time is still in the future.
internal sealed class BookableSlotPolicy(DateTime nowLocal) : IAppointmentSlotPolicy
{
    public bool CanOffer(AppointmentSlot slot, IReadOnlyList<Appointment> confirmedAppointments) =>
        slot.Date.ToDateTime(TimeOnly.FromTimeSpan(slot.StartTime)) > nowLocal &&
        !confirmedAppointments.Any(slot.Overlaps);
}

internal sealed class AvailableAppointmentSlots(
    DateOnly date,
    IReadOnlyList<DoctorAvailabilityRule> rules,
    IReadOnlyList<Appointment> confirmedAppointments,
    IAppointmentSlotPolicy policy) : IEnumerable<AppointmentSlot>
{
    public IEnumerator<AppointmentSlot> GetEnumerator()
    {
        foreach (var rule in rules)
        {
            var duration = TimeSpan.FromMinutes(rule.SlotDurationMinutes);
            for (var start = rule.StartTime; start + duration <= rule.EndTime; start += duration)
            {
                var slot = new AppointmentSlot(date, start, start + duration);
                if (policy.CanOffer(slot, confirmedAppointments))
                {
                    yield return slot;
                }
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
