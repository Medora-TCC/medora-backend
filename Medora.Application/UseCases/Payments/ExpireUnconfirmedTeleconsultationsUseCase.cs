using Medora.Application.Caching;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Payments;

/// <summary>
/// Cancels the paid teleconsultations the doctor did not confirm within <see cref="ConfirmationDeadline"/>
/// and releases the amount reserved on the patient's card.
/// </summary>
public sealed class ExpireUnconfirmedTeleconsultationsUseCase(
    IAppointmentRepository appointmentRepository,
    SettlePaymentOnCancellationUseCase settlePayment,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache,
    ILogger<ExpireUnconfirmedTeleconsultationsUseCase> logger)
{
    public const string ExpiredMessage =
        "O prazo de 3 dias para confirmar esta consulta terminou. Ela foi cancelada e o valor reservado foi liberado ao paciente.";

    /// <summary>
    /// Expires every teleconsultation whose confirmation deadline has passed.
    /// </summary>
    /// <param name="now">The current moment.</param>
    /// <returns>How many teleconsultations were expired.</returns>
    public async Task<int> ExpireDue(DateTimeOffset now)
    {
        var due = await appointmentRepository.GetAwaitingConfirmationPastDeadlineAsync(now - ConfirmationDeadline.Window, now);
        var expired = 0;

        foreach (var appointment in due)
        {
            try
            {
                await Expire(appointment);
                expired++;
            }
            catch (PaymentFailedException exception)
            {
                // A próxima rodada tenta de novo: nada foi gravado para esta consulta.
                logger.LogWarning(exception, "Não foi possível expirar a consulta {AppointmentId}", appointment.Id);
            }
        }

        return expired;
    }

    /// <summary>
    /// Releases the reservation and cancels one teleconsultation.
    /// </summary>
    /// <param name="appointment">The teleconsultation past its confirmation deadline.</param>
    public async Task Expire(Appointment appointment)
    {
        // Primeiro o dinheiro: se o gateway falhar, a consulta continua como estava.
        await settlePayment.ExecuteAsync(appointment, RefundReason.AdministrativeDecision);
        appointment.Cancel(CancellationReason.ConfirmationExpired);
        await unitOfWork.CommitAsync();

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(appointment.TimeZoneId);
        await availabilityCache.InvalidateDay(appointment.DoctorId, ScheduleTime.LocalDate(appointment.StartDateTime, timeZone));
    }
}
