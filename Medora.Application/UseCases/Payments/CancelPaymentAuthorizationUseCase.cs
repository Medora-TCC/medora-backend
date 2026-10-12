using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payments;

public sealed class CancelPaymentAuthorizationUseCase(
    IPaymentGateway gateway,
    IUnitOfWork unitOfWork,
    IAppointmentStateService stateService,
    IAppointmentRepository appointmentRepository)
{
    /// <summary>
    /// Cancels an authorized payment and rejects the appointment.
    /// </summary>
    public async Task ExecuteAsync(long appointmentId)
    {
        var appointment = await appointmentRepository.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException($"Appointment '{appointmentId}' was not found.");
        var payment = await appointmentRepository.GetPaymentByAppointmentIdAsync(appointmentId)
            ?? throw new InvalidOperationException($"Payment for appointment '{appointmentId}' was not found.");

        if (payment.Status != PaymentStatus.Authorized)
            throw new InvalidOperationException("Only an authorized payment can be cancelled.");

        if (string.IsNullOrWhiteSpace(payment.GatewayPaymentId))
            throw new InvalidOperationException("The payment does not have a gateway payment ID.");

        var result = await gateway.CancelAuthorizationAsync(payment.GatewayPaymentId);

        if (!result.Success)
            throw new PaymentFailedException(result.ErrorMessage ?? "Payment authorization cancellation failed.");

        payment.Cancel();
        stateService.Reject(appointment);
        await unitOfWork.CommitAsync();
    }
}
