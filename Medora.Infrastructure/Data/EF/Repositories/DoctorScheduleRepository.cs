using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DoctorScheduleRepository(AppDbContext context) : IDoctorScheduleRepository
{
    public async Task AddRangeAsync(IEnumerable<DoctorSchedule> schedules)
    {
        await context.Set<DoctorSchedule>().AddRangeAsync(schedules);
    }
}
