namespace Medora.Application.UseCases.Appointments.ChangeAppointmentStatus;

public record ChangeAppointmentStatusInput(Guid UserId, long AppointmentId, AppointmentStatusChange Change);
