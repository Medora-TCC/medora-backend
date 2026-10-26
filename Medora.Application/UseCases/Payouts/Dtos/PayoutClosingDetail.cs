namespace Medora.Application.UseCases.Payouts.Dtos;

public record PayoutClosingDetail(PayoutClosingSummary Closing, IReadOnlyList<PayoutClosingItemDetail> Items);
