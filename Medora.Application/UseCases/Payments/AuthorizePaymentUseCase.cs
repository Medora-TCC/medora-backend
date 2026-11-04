using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Payments;

public sealed class AuthorizePaymentUseCase(
    IPaymentGateway gateway,
    IUnitOfWork unitOfWork,
    IAppointmentStateService stateService,
    IAppointmentRepository appointmentRepository)
{
    /// <summary>
    /// Authorizes a teleconsultation payment and moves its appointment to confirmation.
    /// </summary>
    public async Task ExecuteAsync(
        long appointmentId,
        decimal amount,
        string token,
        int installments,
        string paymentMethodId,
        string payerEmail)
    {
        var appointment = await appointmentRepository.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException($"Appointment '{appointmentId}' was not found.");

        if (appointment.Type != AvailabilityType.Online)
            throw new InvalidOperationException("Payment authorization is only available for online appointments.");

        stateService.MoveToAwaitingPayment(appointment);

        var result = await gateway.AuthorizeAsync(appointmentId, amount, token, installments, paymentMethodId, payerEmail);

        if (!result.Success)
            throw new PaymentFailedException(PaymentFailedException.Declined, result.ErrorMessage);

        if (result.Status != PaymentStatus.Authorized)
            throw new PaymentFailedException(PaymentFailedException.Declined, $"Payment authorization returned status '{result.Status}'.");

        var payment = Payment.CreateAuthorized(
            appointment.Id,
            amount,
            result.GatewayPaymentId,
            result.CardBrand,
            result.CardLastFour,
            installments);

        await appointmentRepository.AddPaymentAsync(payment);
        stateService.MoveToAwaitingConfirmation(appointment);
        await unitOfWork.CommitAsync();
    }
}
