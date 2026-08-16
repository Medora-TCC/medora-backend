using System.Globalization;
using FluentValidation;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.UpdateRecurringSchedule;

public class UpdateRecurringScheduleUseCase(
    IValidator<UpdateRecurringScheduleInput> validator,
    IDoctorQueries doctorQueries,
    IDoctorScheduleRepository doctorScheduleRepository,
    IAppointmentRepository appointmentRepository,
    IUnitOfWork unitOfWork)
{
    private const int SearchHorizonDays = 365;

    public async Task<UpdateRecurringScheduleOutput> UpdateRecurringSchedule(UpdateRecurringScheduleInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var doctorId = await doctorQueries.GetDoctorIdByUserId(input.UserId) ?? throw new UnauthorizedAccessException();

        var current = await doctorScheduleRepository.GetByIdAsync(input.ScheduleId, doctorId)
                      ?? throw new NotFoundException("Grade recorrente não encontrada.");

        if (current.RuleType is not RuleType.Available || current.WeekDay is null)
            throw new NotFoundException("Grade recorrente não encontrada.");

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(input.TimeZoneId);

        await EnsureNoAppointmentFallsOutside(current, input, doctorId, timeZone);

        var previousLastDay = EndOrDiscardPrevious(current, input.EffectiveFrom);

        // escrito dessa foram "Domain.Models.X" porque caso não o C# reclama que o nome da entidade e do namespace é o mesmo
        var replacement = new Domain.Models.DoctorSchedule { DoctorId = doctorId };
        replacement.SetRecurringAvailability(
            current.WeekDay.Value,
            input.StartTime,
            input.EndTime,
            input.SlotDurationMinutes,
            input.EffectiveFrom,
            input.RecurrenceEndDate,
            input.Type,
            input.TimeZoneId);

        await doctorScheduleRepository.AddRangeAsync([replacement]);

        await unitOfWork.CommitAsync();

        return new UpdateRecurringScheduleOutput(replacement.Id, previousLastDay);
    }

    private DateOnly? EndOrDiscardPrevious(Domain.Models.DoctorSchedule current, DateOnly effectiveFrom)
    {
        if (effectiveFrom <= current.RecurrenceStartDate)
        {
            doctorScheduleRepository.Remove(current);

            return null;
        }

        var lastDay = effectiveFrom.AddDays(-1);
        current.EndRecurrence(lastDay);

        return lastDay;
    }

    private async Task EnsureNoAppointmentFallsOutside(Domain.Models.DoctorSchedule current, UpdateRecurringScheduleInput input, Guid doctorId, TimeZoneInfo timeZone)
    {
        var from = ToUtc(input.EffectiveFrom, TimeOnly.MinValue, timeZone);
        var horizonEnd = current.RecurrenceEndDate?.AddDays(1) ?? input.EffectiveFrom.AddDays(SearchHorizonDays);
        var to = ToUtc(horizonEnd, TimeOnly.MinValue, timeZone);

        var appointments = await appointmentRepository.GetActiveInRangeAsync(doctorId, from, to);

        var orphaned = appointments
            .Select(appointment => TimeZoneInfo.ConvertTime(appointment.StartDateTime, timeZone))
            .Where(local => local.DayOfWeek == current.WeekDay)
            .Where(local => FallsOutside(TimeOnly.FromDateTime(local.DateTime), input))
            .Select(local => local.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture))
            .ToList();

        if (orphaned.Count > 0)
            throw new ConflictException(
                "Há consultas marcadas que ficariam fora do novo horário. Cancele ou remarque antes de alterar a grade.",
                orphaned);
    }

    private static bool FallsOutside(TimeOnly slotStart, UpdateRecurringScheduleInput input) =>
        slotStart < input.StartTime || slotStart >= input.EndTime;

    private static DateTimeOffset ToUtc(DateOnly date, TimeOnly time, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(time);
        var offset = timeZone.GetUtcOffset(local);

        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}
