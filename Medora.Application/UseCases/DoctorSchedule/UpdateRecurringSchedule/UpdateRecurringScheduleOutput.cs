namespace Medora.Application.UseCases.DoctorSchedule.UpdateRecurringSchedule;

public record UpdateRecurringScheduleOutput(long NewScheduleId, DateOnly? PreviousRuleLastDay);
