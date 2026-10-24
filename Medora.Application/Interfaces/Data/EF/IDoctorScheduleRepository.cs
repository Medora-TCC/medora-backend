using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IDoctorScheduleRepository
{
    Task AddRangeAsync(IEnumerable<DoctorSchedule> schedules);

    Task<DoctorSchedule?> GetByIdAsync(long id, Guid doctorId);

    Task<List<DoctorSchedule>> GetAvailableRulesFromAsync(Guid doctorId, DateOnly from);

    void Remove(DoctorSchedule schedule);
}
