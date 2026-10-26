using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Patients.GetPayments;

public record PatientPaymentOutput(
    long PaymentId,
    long AppointmentId,
    decimal Amount,
    PaymentStatus Status,
    PaymentMethod Method,
    string? CardBrand,
    string? CardLastFour,
    int Installments,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RefundedAt,
    DateTimeOffset AppointmentStartDateTime,
    string DoctorName,
    string? Specialty);

public record GetPatientPaymentsOutput(
    IReadOnlyList<PatientPaymentOutput> Items,
    int Page,
    int PageSize,
    long TotalCount);
