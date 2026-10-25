using Medora.Application.UseCases.Appointments.GetDoctorAppointments;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;
using Medora.Application.UseCases.Doctors.WeekFlow.dtos;
using Medora.Application.UseCases.DoctorSchedule.Queries;
using Medora.Domain.Enums;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IAppointmentQueries
{
    Task<List<AppointmentNotificationQuery>> GetNotificationContacts(IReadOnlyList<long> appointmentIds);

    Task<List<PatientAppointmentQuery>> GetPatientAppointments(Guid patientId, AppointmentListFilter filter, int page,
        int pageSize);

    Task<List<DoctorAppointmentsQuery>> GetDoctorAppointments(
        Guid doctorId,
        int page,
        int pageSize,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken ct = default,
        IReadOnlyCollection<AppointmentStatus>? statuses = null
    );

    Task<bool> HasCompletedAppointment(Guid doctorId, Guid patientId);

    Task<long> CountDoctorAppointments(
    Guid doctorId,
    DateTimeOffset from,
    DateTimeOffset to,
    IReadOnlyList<AppointmentStatus> statuses);

    Task<ActiveTeleconsultationItem?> GetActiveTeleconsultation(
    Guid doctorId, DateTimeOffset now, DateTimeOffset until);

    Task<List<WeekFlowDayItem>> CountCompletedByWeekDay(
    Guid doctorId, DateTimeOffset from, DateTimeOffset to, string timeZoneId);
}