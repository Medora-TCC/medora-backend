namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;

public record GetDoctorDailyScheduleInput(Guid DoctorId, DateOnly Date);
