namespace MedicalRecords.Application.Appointments;

public interface IAppointmentCommand
{
    Task ExecuteAsync(IAppointmentService receiver, CancellationToken ct);
}

public interface IAppointmentCommand<TResult>
{
    Task<TResult> ExecuteAsync(IAppointmentService receiver, CancellationToken ct);
}

public sealed class AppointmentCommandDispatcher(IAppointmentService receiver)
{
    public Task<TResult> DispatchAsync<TResult>(IAppointmentCommand<TResult> command, CancellationToken ct) =>
        command.ExecuteAsync(receiver, ct);

    public Task DispatchAsync(IAppointmentCommand command, CancellationToken ct) =>
        command.ExecuteAsync(receiver, ct);
}

public sealed record BookAppointmentCommand(Guid PatientUserId, AppointmentCreateRequest Request)
    : IAppointmentCommand<AppointmentDto>
{
    public Task<AppointmentDto> ExecuteAsync(IAppointmentService receiver, CancellationToken ct) =>
        receiver.CreateAppointmentAsync(PatientUserId, Request, ct);
}

public sealed record CancelPatientAppointmentCommand(Guid PatientUserId, Guid AppointmentId, string? Reason)
    : IAppointmentCommand
{
    public Task ExecuteAsync(IAppointmentService receiver, CancellationToken ct) =>
        receiver.CancelByPatientAsync(PatientUserId, AppointmentId, Reason, ct);
}

public sealed record CancelDoctorAppointmentCommand(Guid DoctorUserId, Guid AppointmentId, string? Reason)
    : IAppointmentCommand
{
    public Task ExecuteAsync(IAppointmentService receiver, CancellationToken ct) =>
        receiver.CancelByDoctorAsync(DoctorUserId, AppointmentId, Reason, ct);
}

public sealed record CompleteDoctorAppointmentCommand(Guid DoctorUserId, Guid AppointmentId)
    : IAppointmentCommand
{
    public Task ExecuteAsync(IAppointmentService receiver, CancellationToken ct) =>
        receiver.CompleteByDoctorAsync(DoctorUserId, AppointmentId, ct);
}
