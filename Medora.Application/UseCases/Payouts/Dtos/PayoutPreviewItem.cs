namespace Medora.Application.UseCases.Payouts.Dtos;

/// <summary>
/// What a doctor would receive if the closing of the month were generated now.
/// </summary>
public record PayoutPreviewItem(
    Guid DoctorId,
    string DoctorName,
    int CreditCount,
    decimal CreditAmount,
    int DebitCount,
    decimal DebitAmount,
    decimal TotalAmount,
    bool AlreadyClosed,
    List<PayoutPreviewConsultation> Consultations);
