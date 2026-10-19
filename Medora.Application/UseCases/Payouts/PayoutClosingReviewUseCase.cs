using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Payouts;

/// <summary>
/// Administrator review of a closing: approve, record the payment to the doctor or discard it.
/// </summary>
public class PayoutClosingReviewUseCase(IPayoutRepository payoutRepository, IUnitOfWork unitOfWork)
{
    private const int MaxPaymentReferenceLength = 100;

    /// <summary>
    /// Approves a closing pending approval.
    /// </summary>
    /// <param name="adminUserId">The administrator's user identifier.</param>
    /// <param name="closingId">The closing identifier.</param>
    public async Task Approve(Guid adminUserId, long closingId)
    {
        var closing = await GetClosing(closingId);

        if (closing.Status != PayoutClosingStatus.PendingApproval)
            throw new ConflictException("Só um fechamento aguardando aprovação pode ser aprovado.");

        closing.Approve(adminUserId);
        await unitOfWork.CommitAsync();
    }

    /// <summary>
    /// Records that the doctor was paid. In the demonstration the transfer is simulated.
    /// </summary>
    /// <param name="adminUserId">The administrator's user identifier.</param>
    /// <param name="closingId">The closing identifier.</param>
    /// <param name="paidAt">When the transfer was made.</param>
    /// <param name="paymentReference">The transfer reference, such as the Pix end-to-end id.</param>
    public async Task MarkAsPaid(Guid adminUserId, long closingId, DateTimeOffset paidAt, string paymentReference)
    {
        if (string.IsNullOrWhiteSpace(paymentReference) || paymentReference.Trim().Length > MaxPaymentReferenceLength)
            throw new ArgumentException($"Informe a referência do pagamento (até {MaxPaymentReferenceLength} caracteres).");

        var closing = await GetClosing(closingId);

        if (closing.Status != PayoutClosingStatus.Approved)
            throw new ConflictException("Só um fechamento aprovado pode ser marcado como pago.");

        closing.MarkAsPaid(adminUserId, paidAt, paymentReference);
        await unitOfWork.CommitAsync();
    }

    /// <summary>
    /// Discards a closing not paid yet, so its items go back to the next closing.
    /// </summary>
    /// <param name="closingId">The closing identifier.</param>
    public async Task Discard(long closingId)
    {
        var closing = await GetClosing(closingId);

        if (!closing.CanBeDiscarded)
            throw new ConflictException("Um fechamento já pago não pode ser descartado.");

        payoutRepository.RemoveClosing(closing);
        await unitOfWork.CommitAsync();
    }

    private async Task<PayoutClosing> GetClosing(long closingId) =>
        await payoutRepository.GetClosingByIdAsync(closingId) ?? throw new NotFoundException("Fechamento não encontrado.");
}
