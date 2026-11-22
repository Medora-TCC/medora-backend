using Medora.Application.Exceptions;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payments;

public sealed class CapturePaymentUseCase(
    IPaymentGateway gateway,
    IUnitOfWork unitOfWork,
    IAppointmentStateService stateService,
    IAppointmentRepository appointmentRepository,
    IEmailDispatcherService emailDispatcher)
{
    /// <summary>
    /// Captures an authorized appointment payment and confirms the appointment.
    /// </summary>
    public async Task ExecuteAsync(long appointmentId)
    {
        var appointment = await appointmentRepository.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException($"Appointment '{appointmentId}' was not found.");
        var payment = await appointmentRepository.GetPaymentByAppointmentIdAsync(appointmentId)
            ?? throw new InvalidOperationException($"Payment for appointment '{appointmentId}' was not found.");

        if (payment.Status != PaymentStatus.Authorized)
            throw new InvalidOperationException("Only an authorized payment can be captured.");

        if (string.IsNullOrWhiteSpace(payment.GatewayPaymentId))
            throw new InvalidOperationException("The payment does not have a gateway payment ID.");

        var result = await gateway.CaptureAsync(payment.GatewayPaymentId);

        if (!result.Success)
            throw new PaymentFailedException(PaymentFailedException.CaptureFailed, result.ErrorMessage);

        payment.Capture();
        stateService.Confirm(appointment);
        await unitOfWork.CommitAsync();

        await emailDispatcher.SendAppointmentConfirmedAsync(appointment.Id, appointment.TimeZoneId);
    }
}
