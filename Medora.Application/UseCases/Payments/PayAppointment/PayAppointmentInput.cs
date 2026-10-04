namespace Medora.Application.UseCases.Payments.PayAppointment;

public record PayAppointmentInput(
    Guid UserId,
    long AppointmentId,
    string Token,
    string PaymentMethodId,
    int Installments);
