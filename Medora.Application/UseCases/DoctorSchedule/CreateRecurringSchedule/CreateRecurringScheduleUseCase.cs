using FluentValidation;
using Medora.Application.Caching;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.DoctorSchedule.CreateRecurringSchedule;

public class CreateRecurringScheduleUseCase(
    IValidator<CreateRecurringScheduleInput> validator,
    CurrentDoctorHelper currentDoctor,
    IDoctorScheduleRepository doctorScheduleRepository,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache)
{
    public async Task<CreateRecurringScheduleOutput> CreateRecurringSchedule(CreateRecurringScheduleInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var schedules = input.Shifts.Select(shift => CreateRule(doctorId, shift, input)).ToList();

        var existing = await doctorScheduleRepository.GetAvailableRulesFromAsync(doctorId, input.RecurrenceStartDate);
        ScheduleConflicts.EnsureNoOverlap(schedules, existing);

        await doctorScheduleRepository.AddRangeAsync(schedules);
        await unitOfWork.CommitAsync();

        await availabilityCache.InvalidateWindow(doctorId);

        return new CreateRecurringScheduleOutput(schedules.Count);
    }

    private static Domain.Models.DoctorSchedule CreateRule(Guid doctorId, WeeklyShiftInput shift, CreateRecurringScheduleInput input)
    {
        var schedule = new Domain.Models.DoctorSchedule { DoctorId = doctorId };

        schedule.SetRecurringAvailability(
            shift.WeekDay,
            shift.StartTime,
            shift.EndTime,
            input.SlotDurationMinutes,
            input.RecurrenceStartDate,
            input.RecurrenceEndDate,
            shift.Type,
            input.TimeZoneId);

        return schedule;
    }
}
