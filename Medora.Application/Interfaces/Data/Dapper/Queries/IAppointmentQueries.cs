using Medora.Application.UseCases.Appointments.GetDoctorAppointmentsUseCase;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.DoctorSchedule.Queries;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IAppointmentQueries
{
    Task<List<AppointmentNotificationQuery>> GetNotificationContacts(IReadOnlyList<long> appointmentIds);

    Task<List<PatientAppointmentQuery>> GetPatientAppointments(Guid patientId, AppointmentListFilter filter, int page, int pageSize);

    Task<List<DoctorAppointmentQuery>> GetDoctorAppointments(Guid doctorId, DoctorAppointmentFilter filter, int page, int pageSize
    );
}
