using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.WeekFlow.dtos;
using Medora.Domain.Enums;
using DoctorScheduleModel = Medora.Domain.Models.DoctorSchedule;

namespace Medora.Application.UseCases.Doctors.WeekFlow;

public class GetWeekFlowUseCase(
    TimeProvider timeProvider,
    IDoctorQueries doctorQueries,
    IAppointmentQueries appointmentQueries)
{
    public async Task<WeekFlowResponse> Execute(Guid userId, WeekFlowPeriod period)
    {
        if (!Enum.IsDefined(period))
            throw new ArgumentException("Período inválido.");

        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var timeZoneId = doctor.TimeZoneId is { } tz && ScheduleTime.IsKnownTimeZone(tz)
            ? tz
            : DoctorScheduleModel.DefaultTimeZoneId;
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        var days = (int)period;
        var today = ScheduleTime.LocalDate(timeProvider.GetUtcNow(), timeZone);

        var fromUtc = ScheduleTime.ToUtc(today.AddDays(-(days - 1)), TimeOnly.MinValue, timeZone);
        var toUtc = ScheduleTime.ToUtc(today.AddDays(1), TimeOnly.MinValue, timeZone);

        var rows = await appointmentQueries.CountCompletedByWeekDay(
            doctor.DoctorId, fromUtc, toUtc, timeZoneId);

        var countsByDay = rows.ToDictionary(r => r.DayOfWeek, r => r.Count);

        var allDays = Enumerable.Range(1, 7)
            .Select(day => new WeekFlowDayItem(day, countsByDay.GetValueOrDefault(day)))
            .ToList();

        return new WeekFlowResponse(period, allDays);
    }
}