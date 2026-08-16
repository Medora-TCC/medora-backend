using FluentValidation;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.DoctorSchedule.CreateSpecificAvailability;

public class CreateSpecificAvailabilityUseCase(
    IValidator<CreateSpecificAvailabilityInput> validator,
    IDoctorQueries doctorQueries,
    IDoctorScheduleRepository doctorScheduleRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<CreateSpecificAvailabilityOutput> CreateSpecificAvailability(CreateSpecificAvailabilityInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var doctorId = await doctorQueries.GetDoctorIdByUserId(input.UserId) ?? throw new UnauthorizedAccessException();

        var schedule = new Domain.Models.DoctorSchedule { DoctorId = doctorId };
        schedule.SetSpecificAvailability(
            input.Date,
            input.StartTime,
            input.EndTime,
            input.SlotDurationMinutes,
            input.Type,
            input.TimeZoneId);

        await doctorScheduleRepository.AddRangeAsync([schedule]);

        await unitOfWork.CommitAsync();

        return new CreateSpecificAvailabilityOutput(schedule.Id);
    }
}
