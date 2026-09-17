namespace Medora.Application.UseCases.Appointments.GetPatientAppointments;

public record GetPatientAppointmentsInput(
    Guid UserId,
    AppointmentListFilter Filter = AppointmentListFilter.Upcoming,
    int Page = 1,
    int PageSize = 20);
