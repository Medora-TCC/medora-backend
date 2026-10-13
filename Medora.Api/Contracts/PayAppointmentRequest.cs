namespace Medora.Api.Contracts;

public record PayAppointmentRequest(string Token, string PaymentMethodId, int Installments);
