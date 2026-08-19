using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IAppointmentRepository
{
    Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end);
}
