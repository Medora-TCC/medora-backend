namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public record GetDoctorAppointmentsInput(
    Guid UserId,
    DoctorAppointmentsFilter Filter = DoctorAppointmentsFilter.Today,
    int Page = 1,
    int PageSize = 20
);