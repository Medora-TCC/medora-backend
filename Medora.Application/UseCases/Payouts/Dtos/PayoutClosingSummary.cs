using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts.Dtos;

public record PayoutClosingSummary
{
    public long Id { get; init; }
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = string.Empty;
    public DateOnly ReferenceMonth { get; init; }
    public PayoutClosingStatus Status { get; init; }
    public decimal TotalAmount { get; init; }
    public int ItemCount { get; init; }
    public DateTime? ApprovedAt { get; init; }
    public DateTime? PaidAt { get; init; }
    public string? PaymentReference { get; init; }
    public PixKeyType? PixKeyType { get; init; }
    public string? PixKey { get; init; }
}
