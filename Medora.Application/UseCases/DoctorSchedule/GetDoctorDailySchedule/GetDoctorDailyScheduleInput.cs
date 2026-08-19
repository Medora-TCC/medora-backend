namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;

public record GetDoctorDailyScheduleInput(Guid UserId, DateOnly Date);
