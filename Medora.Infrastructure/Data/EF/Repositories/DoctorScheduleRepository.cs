using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DoctorScheduleRepository(AppDbContext context) : IDoctorScheduleRepository
{
    public async Task AddRangeAsync(IEnumerable<DoctorSchedule> schedules)
    {
        await context.Set<DoctorSchedule>().AddRangeAsync(schedules);
    }

    public async Task<DoctorSchedule?> GetByIdAsync(long id, Guid doctorId)
    {
        return await context.Set<DoctorSchedule>().FirstOrDefaultAsync(s => s.Id == id && s.DoctorId == doctorId && s.DeletedAt == null);
    }

    public void Remove(DoctorSchedule schedule)
    {
        context.Set<DoctorSchedule>().Remove(schedule);
    }
}
