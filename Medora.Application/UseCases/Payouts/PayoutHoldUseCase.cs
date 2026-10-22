using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Payouts;

/// <summary>
/// Lets the administrator hold the payout of a teleconsultation with a problem, keeping it out of the
/// closings until it is released.
/// </summary>
public class PayoutHoldUseCase(
    IPayoutRepository payoutRepository,
    IAppointmentIssueRepository issueRepository,
    IUnitOfWork unitOfWork)
{
    private const int MaxReasonLength = 500;

    /// <summary>
    /// Holds the payout of a teleconsultation.
    /// </summary>
    /// <param name="adminUserId">The administrator's user identifier.</param>
    /// <param name="appointmentId">The appointment identifier.</param>
    /// <param name="reason">Why the payout is held.</param>
    public async Task Hold(Guid adminUserId, long appointmentId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > MaxReasonLength)
            throw new ArgumentException($"Informe o motivo da retenção (até {MaxReasonLength} caracteres).");

        var payment = await GetUncreditedPayment(appointmentId);

        if (payment.Status != PaymentStatus.Captured)
            throw new ConflictException("Só o pagamento de uma consulta confirmada pode ser retido.");

        payment.Hold(reason, adminUserId);
        await unitOfWork.CommitAsync();
    }

    /// <summary>
    /// Releases a held payout, so it can enter the next closing.
    /// </summary>
    /// <param name="appointmentId">The appointment identifier.</param>
    public async Task Release(long appointmentId)
    {
        var payment = await GetUncreditedPayment(appointmentId);

        if (!payment.IsHeld)
            throw new ConflictException("O repasse desta consulta não está retido.");

        if (await issueRepository.HasOpenIssueAsync(appointmentId))
            throw new ConflictException("Há um relato do paciente aberto: resolva o relato (liberar ou estornar).");

        payment.ReleaseHold();
        await unitOfWork.CommitAsync();
    }

    private async Task<Payment> GetUncreditedPayment(long appointmentId)
    {
        var payment = await payoutRepository.GetPaymentByAppointmentIdAsync(appointmentId)
                      ?? throw new NotFoundException("Pagamento não encontrado.");

        if (await payoutRepository.IsCreditedAsync(payment.Id))
            throw new ConflictException("Esta consulta já entrou em um fechamento. Descarte o fechamento antes de reter.");

        return payment;
    }
}
