using FluentValidation;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public class GetDoctorAppointmentsUseCase(
    IValidator<GetDoctorAppointmentsInput> validator,
    IAppointmentQueries appointmentQueries,
    CurrentDoctorHelper currentDoctorHelper
)
{
    public async Task<GetDoctorAppointmentsOutput> GetDoctorAppointments(GetDoctorAppointmentsInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var doctorId = await currentDoctorHelper.ResolveDoctorId(input.UserId);

        var rows = await appointmentQueries.GetDoctorAppointments(doctorId, input.Filter, input.Page,
            input.PageSize);

        var items = rows.Select(ToOutput).ToList();

        return new GetDoctorAppointmentsOutput(items, input.Page, input.PageSize,
            rows.Count == 0 ? 0 : rows[0].TotalCount);
    }

    private static DoctorAppointmentsOutput ToOutput(DoctorAppointmentsQuery row)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(row.TimeZoneId);

        return new DoctorAppointmentsOutput(
            row.AppointmentId,
            row.PatientId,
            row.PatientName,
            new DateTimeOffset(row.StartDateTime, TimeSpan.Zero),
            new DateTimeOffset(row.EndDateTime, TimeSpan.Zero),
            ScheduleTime.FormatLocal(row.StartDateTime, timeZone),
            row.Status,
            row.Type,
            row.TimeZoneId,
            row.MeetingUrl,
            row.Platform,
            row.MeetingCode
        );
    }
}