using Medora.Application.UseCases.Appointments.GetDoctorAppointments;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.DoctorSchedule.Queries;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IAppointmentQueries
{
    Task<List<AppointmentNotificationQuery>> GetNotificationContacts(IReadOnlyList<long> appointmentIds);

    Task<List<PatientAppointmentQuery>> GetPatientAppointments(Guid patientId, AppointmentListFilter filter, int page,
        int pageSize);

    Task<List<DoctorAppointmentsQuery>> GetDoctorAppointments(
        Guid doctorId,
        DoctorAppointmentsFilter filter,
        int page,
        int pageSize,
        CancellationToken ct = default);
}