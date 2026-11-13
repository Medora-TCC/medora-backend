using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Payments;

/// <summary>
/// Lets the doctor answer a paid teleconsultation: confirming captures the reserved amount,
/// rejecting releases the reservation without charging the patient.
/// </summary>
public class TeleconsultationConfirmationUseCase(
    CurrentDoctorHelper currentDoctor,
    IAppointmentRepository appointmentRepository,
    CapturePaymentUseCase capturePayment,
    CancelPaymentAuthorizationUseCase cancelAuthorization,
    ExpireUnconfirmedTeleconsultationsUseCase expireUnconfirmed,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Confirms the teleconsultation and captures the payment. Past the confirmation deadline, the
    /// teleconsultation is cancelled and the reservation released instead.
    /// </summary>
    /// <param name="userId">The logged doctor's user identifier.</param>
    /// <param name="appointmentId">The appointment identifier.</param>
    /// <exception cref="ConflictException">The confirmation deadline has passed.</exception>
    public async Task Confirm(Guid userId, long appointmentId)
    {
        var (appointment, payment) = await EnsureAwaitingConfirmation(userId, appointmentId);

        var authorizedAt = payment.AuthorizedAt ?? new DateTimeOffset(DateTime.SpecifyKind(payment.CreatedAt, DateTimeKind.Utc));

        if (ConfirmationDeadline.HasPassed(authorizedAt, appointment.StartDateTime, timeProvider.GetUtcNow()))
        {
            await expireUnconfirmed.Expire(appointment);
            throw new ConflictException(ExpireUnconfirmedTeleconsultationsUseCase.ExpiredMessage);
        }

        await capturePayment.ExecuteAsync(appointmentId);
    }

    /// <summary>
    /// Rejects the teleconsultation and cancels the payment reservation.
    /// </summary>
    /// <param name="userId">The logged doctor's user identifier.</param>
    /// <param name="appointmentId">The appointment identifier.</param>
    public async Task Reject(Guid userId, long appointmentId)
    {
        await EnsureAwaitingConfirmation(userId, appointmentId);
        await cancelAuthorization.ExecuteAsync(appointmentId);
    }

    private async Task<(Appointment Appointment, Payment Payment)> EnsureAwaitingConfirmation(Guid userId, long appointmentId)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(userId);
        var appointment = await appointmentRepository.GetByIdAsync(appointmentId);

        if (appointment is null || appointment.DoctorId != doctorId)
            throw new NotFoundException("Consulta não encontrada.");

        if (appointment.Type != AvailabilityType.Online || appointment.Status != AppointmentStatus.AwaitingConfirmation)
            throw new ConflictException("Esta consulta não está aguardando confirmação.");

        var payment = await appointmentRepository.GetPaymentByAppointmentIdAsync(appointmentId);

        if (payment is null || payment.Status != PaymentStatus.Authorized)
            throw new ConflictException("Esta consulta não tem um pagamento reservado.");

        return (appointment, payment);
    }
}
