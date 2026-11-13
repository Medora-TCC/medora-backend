using Medora.Api.Contracts;
using Medora.Api.Filters;
using Medora.Application.UseCases.Payments;
using Medora.Application.UseCases.Payments.PayAppointment;
using Medora.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Medora.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/appointments")]
public class PaymentController(
    PayAppointmentUseCase payAppointmentUseCase,
    TeleconsultationConfirmationUseCase teleconsultationConfirmationUseCase) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    /// <summary>
    /// Authorizes the card payment of a teleconsultation. The card token comes from the mobile app.
    /// </summary>
    [HttpPost("{id:long}/payment")]
    [Audit(AuditProcesses.AuthorizePayment, ResourceType = "Appointment", ResourceIdRouteKey = "id", Critical = true)]
    public async Task<IActionResult> Pay(long id, [FromBody] PayAppointmentRequest request)
    {
        await payAppointmentUseCase.PayAppointment(new PayAppointmentInput(
            CurrentUserId,
            id,
            request.Token,
            request.PaymentMethodId,
            request.Installments));

        return NoContent();
    }

    /// <summary>
    /// Confirms a paid teleconsultation as the doctor and captures the reserved amount.
    /// </summary>
    [HttpPost("{id:long}/confirm")]
    [Audit(AuditProcesses.ConfirmTeleconsultation, ResourceType = "Appointment", ResourceIdRouteKey = "id", Critical = true)]
    [Authorize(Policy = "Doctor")]
    public async Task<IActionResult> Confirm(long id)
    {
        await teleconsultationConfirmationUseCase.Confirm(CurrentUserId, id);

        return NoContent();
    }

    /// <summary>
    /// Rejects a paid teleconsultation as the doctor and releases the reservation without charging.
    /// </summary>
    [HttpPost("{id:long}/reject")]
    [Audit(AuditProcesses.RejectTeleconsultation, ResourceType = "Appointment", ResourceIdRouteKey = "id", Critical = true)]
    [Authorize(Policy = "Doctor")]
    public async Task<IActionResult> Reject(long id)
    {
        await teleconsultationConfirmationUseCase.Reject(CurrentUserId, id);

        return NoContent();
    }
}
