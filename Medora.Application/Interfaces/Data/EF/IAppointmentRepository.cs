using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IAppointmentRepository
{
    Task AddAsync(Appointment appointment);

    Task<Appointment?> GetByIdAsync(long appointmentId);

    Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end);

    Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId);

    /// <summary>
    /// Gets the paid teleconsultations still awaiting confirmation whose payment was reserved before
    /// <paramref name="authorizedBefore"/> or that already started.
    /// </summary>
    Task<List<Appointment>> GetAwaitingConfirmationPastDeadlineAsync(DateTimeOffset authorizedBefore, DateTimeOffset now);

    Task AddPaymentAsync(Payment payment);

    Task<decimal?> GetDoctorTeleconsultationPriceAsync(Guid doctorId);
}
