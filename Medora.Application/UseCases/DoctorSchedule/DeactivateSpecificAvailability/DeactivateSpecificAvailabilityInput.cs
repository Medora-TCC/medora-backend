namespace Medora.Application.UseCases.DoctorSchedule.DeactivateSpecificAvailability;

public record DeactivateSpecificAvailabilityInput(Guid UserId, long ScheduleId);
