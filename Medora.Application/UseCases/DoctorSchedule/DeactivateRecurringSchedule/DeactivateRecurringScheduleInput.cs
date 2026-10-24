namespace Medora.Application.UseCases.DoctorSchedule.DeactivateRecurringSchedule;

public record DeactivateRecurringScheduleInput(Guid UserId, long ScheduleId, DateOnly EffectiveFrom);
