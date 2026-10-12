using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Payments;

/// <summary>
/// Releases the money of an appointment that is being cancelled: a reserved payment is cancelled
/// without charge and a captured payment is refunded. It does not commit nor change the appointment.
/// </summary>
public sealed class SettlePaymentOnCancellationUseCase(
    IPaymentGateway gateway,
    IAppointmentRepository appointmentRepository)
{
    /// <summary>
    /// Cancels the reservation or refunds the capture of the appointment payment, when there is one.
    /// </summary>
    /// <param name="appointment">The appointment being cancelled.</param>
    /// <param name="refundReason">The reason recorded when a captured payment is refunded.</param>
    public async Task ExecuteAsync(Appointment appointment, RefundReason refundReason)
    {
        var payment = await appointmentRepository.GetPaymentByAppointmentIdAsync(appointment.Id);

        if (payment is null || string.IsNullOrWhiteSpace(payment.GatewayPaymentId))
            return;

        switch (payment.Status)
        {
            case PaymentStatus.Authorized:
            {
                var result = await gateway.CancelAuthorizationAsync(payment.GatewayPaymentId);

                if (!result.Success)
                    throw new PaymentFailedException(result.ErrorMessage ?? "Payment authorization cancellation failed.");

                payment.Cancel();
                break;
            }

            case PaymentStatus.Captured:
            {
                var result = await gateway.RefundAsync(payment.GatewayPaymentId, refundReason.ToString());

                if (!result.Success)
                    throw new PaymentFailedException(result.ErrorMessage ?? "Payment refund failed.");

                payment.Refund(refundReason);
                break;
            }
        }
    }
}
