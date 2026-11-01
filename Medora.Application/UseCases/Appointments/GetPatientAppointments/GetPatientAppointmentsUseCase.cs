using FluentValidation;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Appointments.GetPatientAppointments;

public class GetPatientAppointmentsUseCase(
    IValidator<GetPatientAppointmentsInput> validator,
    CurrentPatientHelper currentPatient,
    IAppointmentQueries appointmentQueries,
    ILogger<GetPatientAppointmentsUseCase> logger)
{
    public async Task<GetPatientAppointmentsOutput> GetPatientAppointments(GetPatientAppointmentsInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var patientId = await currentPatient.ResolvePatientId(input.UserId);

        var rows = await appointmentQueries.GetPatientAppointments(patientId, input.Filter, input.Page, input.PageSize);

        var items = rows.Select(ToOutput).ToList();

        return new GetPatientAppointmentsOutput(items, input.Page, input.PageSize, rows.Count == 0 ? 0 : rows[0].TotalCount);
    }

    private static PatientAppointmentOutput ToOutput(PatientAppointmentQuery row)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(row.TimeZoneId);

        return new PatientAppointmentOutput(
            row.AppointmentId,
            row.MeetingCode,
            new DateTimeOffset(row.StartDateTime, TimeSpan.Zero),
            new DateTimeOffset(row.EndDateTime, TimeSpan.Zero),
            ScheduleTime.FormatLocal(row.StartDateTime, timeZone),
            row.Status,
            row.Type,
            row.DoctorId,
            row.DoctorName);
    }
}
