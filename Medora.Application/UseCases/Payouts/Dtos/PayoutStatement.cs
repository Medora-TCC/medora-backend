namespace Medora.Application.UseCases.Payouts.Dtos;

public record PayoutStatement(
    decimal ToReceiveAmount,
    decimal EligibleAmount,
    decimal HeldAmount,
    decimal InClosingAmount,
    decimal PaidAmount,
    decimal PendingDebitAmount,
    IReadOnlyList<PayoutStatementLine> Lines,
    IReadOnlyList<PayoutClosingSummary> Closings);
