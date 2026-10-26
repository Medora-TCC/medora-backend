using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Patients.GetPayments;

public record PatientPaymentQuery(
    long PaymentId,
    long AppointmentId,
    decimal Amount,
    PaymentStatus Status,
    PaymentMethod Method,
    string? CardBrand,
    string? CardLastFour,
    int Installments,
    DateTime CreatedAt,
    DateTime? RefundedAt,
    DateTime AppointmentStartDateTime,
    string DoctorName,
    string? Specialty,
    long TotalCount);
