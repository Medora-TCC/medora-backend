using FluentValidation;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public class GetDoctorAppointmentsUseCase(
    IValidator<GetDoctorAppointmentsInput> validator,
    IAppointmentQueries appointmentQueries,
    CurrentDoctorHelper currentDoctorHelper,
    IAddressRepository addressRepository
)
{
    public async Task<GetDoctorAppointmentsOutput> GetDoctorAppointments(GetDoctorAppointmentsInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var doctorId = await currentDoctorHelper.ResolveDoctorId(input.UserId);
        
        var page = Math.Max(input.Page, 1);
        var pageSize = Math.Clamp(input.PageSize, 1, 100);
        
        var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
        var today = localNow.Date;

        DateTimeOffset ToUtc(DateTime localDate)
        {
            return new DateTimeOffset(localDate, tz.GetUtcOffset(localDate)).ToUniversalTime();
        }

        (DateTimeOffset? from, DateTimeOffset? to) range = input.Filter switch
        {
            DoctorAppointmentsFilter.Today =>
                (ToUtc(today), ToUtc(today.AddDays(1))),
            DoctorAppointmentsFilter.Tomorrow =>
                (ToUtc(today.AddDays(1)), ToUtc(today.AddDays(2))),
            DoctorAppointmentsFilter.Week =>
                (ToUtc(today.AddDays(-(int)today.DayOfWeek)),
                    ToUtc(today.AddDays(7 - (int)today.DayOfWeek))),
            DoctorAppointmentsFilter.Recent =>
                (ToUtc(today.AddDays(-(int)today.DayOfWeek - 7)), null),
            DoctorAppointmentsFilter.All =>
                (null, null),
            _ => (ToUtc(today), ToUtc(today.AddDays(1)))

        };
        IReadOnlyCollection<AppointmentStatus>? statuses = input.Status is { } s ? [s] : null;

        var from = range.from;
        var to = range.to;

        var rows = await appointmentQueries.GetDoctorAppointments(doctorId, page, pageSize, from, to, statuses: statuses);
        
        var address = rows.Any(r => r.Type == AvailabilityType.InPerson)
            ? await addressRepository.GetByDoctorIdAsync(doctorId)
            : null;

        var items = rows.Select(r  => ToOutput(r, address)).ToList();

        return new GetDoctorAppointmentsOutput(items, input.Page, input.PageSize,
            rows.Count == 0 ? 0 : rows[0].TotalCount);
    }

    private static DoctorAppointmentsOutput ToOutput(DoctorAppointmentsQuery row, Address? address)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(row.TimeZoneId);
        
        var location = row.Type == AvailabilityType.InPerson && address is not null
            ? new AddressOutput(
                address.Street,
                address.Number,
                address.Complement,
                address.Neighborhood,
                address.City,
                address.State,
                address.PostalCode)
            : null;
        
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
            row.MeetingCode,
            location
        );
    }
}