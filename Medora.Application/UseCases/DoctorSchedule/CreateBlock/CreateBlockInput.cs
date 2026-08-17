namespace Medora.Application.UseCases.DoctorSchedule.CreateBlock;

public record CreateBlockInput(Guid UserId, DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, string TimeZoneId);
