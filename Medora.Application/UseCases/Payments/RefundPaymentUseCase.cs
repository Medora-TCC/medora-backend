using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payments;

public sealed class RefundPaymentUseCase(
    IPaymentGateway gateway,
    IUnitOfWork unitOfWork,
    IAppointmentStateService stateService,
    IAppointmentRepository appointmentRepository)
{
    /// <summary>
    /// Refunds a captured payment and marks the appointment for rescheduling.
    /// </summary>
    public async Task ExecuteAsync(long appointmentId, RefundReason reason)
    {
        var appointment = await appointmentRepository.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException($"Appointment '{appointmentId}' was not found.");
        var payment = await appointmentRepository.GetPaymentByAppointmentIdAsync(appointmentId)
            ?? throw new InvalidOperationException($"Payment for appointment '{appointmentId}' was not found.");

        if (payment.Status != PaymentStatus.Captured)
            throw new InvalidOperationException("Only a captured payment can be refunded.");

        if (string.IsNullOrWhiteSpace(payment.GatewayPaymentId))
            throw new InvalidOperationException("The payment does not have a gateway payment ID.");

        var result = await gateway.RefundAsync(payment.GatewayPaymentId, reason.ToString());

        if (!result.Success)
            throw new PaymentFailedException(PaymentFailedException.RefundFailed, result.ErrorMessage);

        payment.Refund(reason);
        stateService.MarkAsRescheduleNeeded(appointment);
        await unitOfWork.CommitAsync();
    }
}
