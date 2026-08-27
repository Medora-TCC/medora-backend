using Medora.Application.UseCases.DoctorSchedule.Queries;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IDoctorScheduleQueries
{
    public Task<List<AppointmentScheduleQuery>> GetDoctorDailySchedule(Guid doctorId, DateOnly date);

    public Task<List<AvailableSlotQuery>> GetDoctorAvailableSlots(Guid doctorId, DateOnly from, DateOnly to);
}
