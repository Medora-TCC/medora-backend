using Medora.Application.UseCases.Payouts.Dtos;
using Medora.Application.UseCases.Payouts.Queries;
using Medora.Domain.Enums;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IPayoutQueries
{
    Task<Dictionary<Guid, string>> GetDoctorNames(IReadOnlyCollection<Guid> doctorIds);

    Task<List<PayoutClosingSummary>> ListClosings(DateOnly? referenceMonth, PayoutClosingStatus? status, Guid? doctorId);

    Task<PayoutClosingSummary?> GetClosing(long closingId);

    Task<List<PayoutClosingItemDetail>> GetClosingItems(long closingId);

    Task<List<PayoutStatementRow>> GetStatementRows(Guid doctorId);

    /// <summary>
    /// Gets captured teleconsultations already past and not completed, plus the held ones.
    /// </summary>
    Task<List<PayoutAttentionItem>> GetAttentionItems();
}
