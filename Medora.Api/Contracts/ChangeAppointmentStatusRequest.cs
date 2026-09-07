using Medora.Application.UseCases.Appointments.ChangeAppointmentStatus;

namespace Medora.Api.Contracts;

public record ChangeAppointmentStatusRequest(AppointmentStatusChange Status);
