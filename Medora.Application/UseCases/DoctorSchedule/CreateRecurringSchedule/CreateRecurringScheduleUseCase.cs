using FluentValidation;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.DoctorSchedule.CreateRecurringSchedule;

public class CreateRecurringScheduleUseCase(
    IValidator<CreateRecurringScheduleInput> validator,
    IDoctorQueries doctorQueries,
    IDoctorScheduleRepository doctorScheduleRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<CreateRecurringScheduleOutput> CreateRecurringSchedule(CreateRecurringScheduleInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var doctorId = await doctorQueries.GetDoctorIdByUserId(input.UserId) ?? throw new UnauthorizedAccessException();

        var schedules = input.Shifts.Select(shift => CreateRule(doctorId, shift, input)).ToList();

        await doctorScheduleRepository.AddRangeAsync(schedules);
        await unitOfWork.CommitAsync();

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
