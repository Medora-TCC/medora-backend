using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Payouts.Dtos;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts;

/// <summary>
/// Read side of the payouts: closings and attention items for the administrator, and the
/// doctor's own statement ("Meus ganhos").
/// </summary>
public class GetPayoutsUseCase(IPayoutQueries payoutQueries, CurrentDoctorHelper currentDoctor)
{
    /// <summary>
    /// Lists closings, optionally filtered by month, status and doctor.
    /// </summary>
    public async Task<List<PayoutClosingSummary>> ListClosings(DateOnly? referenceMonth, PayoutClosingStatus? status, Guid? doctorId) =>
        await payoutQueries.ListClosings(referenceMonth, status, doctorId);

    /// <summary>
    /// Gets a closing with its items, as the administrator.
    /// </summary>
    /// <param name="closingId">The closing identifier.</param>
    public async Task<PayoutClosingDetail> GetClosing(long closingId)
    {
        var closing = await payoutQueries.GetClosing(closingId) ?? throw new NotFoundException("Fechamento não encontrado.");

        return new PayoutClosingDetail(closing, await payoutQueries.GetClosingItems(closingId));
    }

    /// <summary>
    /// Gets past teleconsultations not completed by the doctor and the held payouts.
    /// </summary>
    public async Task<List<PayoutAttentionItem>> GetAttentionItems() => await payoutQueries.GetAttentionItems();

    /// <summary>
    /// Gets the logged doctor's statement: each captured teleconsultation with its payout status,
    /// the totals by status and the closings.
    /// </summary>
    /// <param name="userId">The logged doctor's user identifier.</param>
    public async Task<PayoutStatement> GetDoctorStatement(Guid userId)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(userId);
        var lines = (await payoutQueries.GetStatementRows(doctorId)).Select(PayoutRules.ToLine).ToList();
        var closings = await payoutQueries.ListClosings(null, null, doctorId);

        decimal SumOf(PayoutLineStatus status) => lines.Where(line => line.Status == status).Sum(line => line.Amount);

        return new PayoutStatement(
            SumOf(PayoutLineStatus.ToReceive),
            SumOf(PayoutLineStatus.Eligible),
            SumOf(PayoutLineStatus.Held),
            SumOf(PayoutLineStatus.InClosing),
            SumOf(PayoutLineStatus.Paid),
            lines.Where(line => line.RefundedAfterCredit && line.DebitClosingId is null).Sum(line => line.Amount),
            lines,
            closings);
    }

    /// <summary>
    /// Gets one of the logged doctor's closings with its items.
    /// </summary>
    /// <param name="userId">The logged doctor's user identifier.</param>
    /// <param name="closingId">The closing identifier.</param>
    public async Task<PayoutClosingDetail> GetDoctorClosing(Guid userId, long closingId)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(userId);
        var closing = await payoutQueries.GetClosing(closingId);

        if (closing is null || closing.DoctorId != doctorId)
            throw new NotFoundException("Fechamento não encontrado.");

        return new PayoutClosingDetail(closing, await payoutQueries.GetClosingItems(closingId));
    }
}
