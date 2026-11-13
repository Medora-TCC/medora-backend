using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public record GetDoctorAppointmentsInput(
    Guid UserId,
    DoctorAppointmentsFilter Filter = DoctorAppointmentsFilter.Today,
    AppointmentStatus? Status = null,
    int Page = 1,
    int PageSize = 20
);