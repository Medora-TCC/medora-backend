using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IAppointmentRepository
{
    Task AddAsync(Appointment appointment);

    Task<Appointment?> GetByIdAsync(long appointmentId);

    Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end);

    Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId);

    Task AddPaymentAsync(Payment payment);

    Task<decimal?> GetDoctorTeleconsultationPriceAsync(Guid doctorId);
}
