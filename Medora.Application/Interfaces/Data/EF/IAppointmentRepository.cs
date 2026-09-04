using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IAppointmentRepository
{
    // TODO: chamar DoctorAvailabilityCache.InvalidateDay(doctorId, dataLocalDoMedico) depois do commit de Appointment.
    // a data e a LOCAL do medico, tipo, uma consulta as 22h em sp cai no dia seguinte em UTC e invalidaria a chave errada.

    Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end);
}
