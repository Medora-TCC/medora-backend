using Medora.Application.Caching;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.DeactivateRecurringSchedule;

public class DeactivateRecurringScheduleUseCase(
    CurrentDoctorHelper currentDoctor,
    IDoctorScheduleRepository doctorScheduleRepository,
    IAppointmentRepository appointmentRepository,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache)
{
    private const int SearchHorizonDays = 365;

    public async Task<DeactivateRecurringScheduleOutput> DeactivateRecurringSchedule(DeactivateRecurringScheduleInput input)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var current = await doctorScheduleRepository.GetByIdAsync(input.ScheduleId, doctorId)
                      ?? throw new NotFoundException("Grade recorrente não encontrada.");

        if (current.RuleType is not RuleType.Available || current.WeekDay is null)
            throw new NotFoundException("Grade recorrente não encontrada.");

        if (input.EffectiveFrom <= ScheduleTime.TodayIn(current.TimeZoneId))
            throw new ArgumentException("A desativação só pode valer a partir de amanhã.");

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(current.TimeZoneId);

        await EnsureNoAppointmentsFrom(current, input.EffectiveFrom, doctorId, timeZone);

        DateOnly? lastDay = null;

        if (input.EffectiveFrom <= current.RecurrenceStartDate)
        {
            doctorScheduleRepository.Remove(current);
        }
        else
        {
            lastDay = input.EffectiveFrom.AddDays(-1);
            current.EndRecurrence(lastDay.Value);
        }

        await unitOfWork.CommitAsync();

        await availabilityCache.InvalidateWindow(doctorId);

        return new DeactivateRecurringScheduleOutput(lastDay);
    }

    private async Task EnsureNoAppointmentsFrom(Domain.Models.DoctorSchedule current, DateOnly effectiveFrom, Guid doctorId, TimeZoneInfo timeZone)
    {
        var from = ScheduleTime.ToUtc(effectiveFrom, TimeOnly.MinValue, timeZone);
        var horizonEnd = current.RecurrenceEndDate?.AddDays(1) ?? effectiveFrom.AddDays(SearchHorizonDays);
        var to = ScheduleTime.ToUtc(horizonEnd, TimeOnly.MinValue, timeZone);

        var appointments = await appointmentRepository.GetActiveInRangeAsync(doctorId, from, to);

        var orphaned = appointments
            .Select(appointment => TimeZoneInfo.ConvertTime(appointment.StartDateTime, timeZone))
            .Where(local => local.DayOfWeek == current.WeekDay)
            .Where(local => TimeOnly.FromDateTime(local.DateTime) >= current.StartTime && TimeOnly.FromDateTime(local.DateTime) < current.EndTime)
            .Select(local => ScheduleTime.FormatLocal(local, timeZone))
            .ToList();

        if (orphaned.Count > 0)
            throw new ConflictException("Há consultas marcadas nesse horário depois da data escolhida. Cancele ou remarque antes de desativar.", orphaned);
    }
}
