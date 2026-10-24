using FluentValidation;
using Medora.Application.Caching;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.DoctorSchedule.CreateSpecificAvailability;

public class CreateSpecificAvailabilityUseCase(
    IValidator<CreateSpecificAvailabilityInput> validator,
    CurrentDoctorHelper currentDoctor,
    IDoctorScheduleRepository doctorScheduleRepository,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache)
{
    public async Task<CreateSpecificAvailabilityOutput> CreateSpecificAvailability(CreateSpecificAvailabilityInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var schedule = new Domain.Models.DoctorSchedule { DoctorId = doctorId };
        schedule.SetSpecificAvailability(
            input.Date,
            input.StartTime,
            input.EndTime,
            input.SlotDurationMinutes,
            input.Type,
            input.TimeZoneId);

        var existing = await doctorScheduleRepository.GetAvailableRulesFromAsync(doctorId, input.Date);
        ScheduleConflicts.EnsureNoOverlap([schedule], existing);

        await doctorScheduleRepository.AddRangeAsync([schedule]);

        await unitOfWork.CommitAsync();

        await availabilityCache.InvalidateDay(doctorId, input.Date);

        return new CreateSpecificAvailabilityOutput(schedule.Id);
    }
}
