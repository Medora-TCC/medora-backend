using System.Security.Claims;
using Medora.Api.Contracts;
using Medora.Application.UseCases.Payments.PayAppointment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/appointments")]
public class PaymentController(PayAppointmentUseCase payAppointmentUseCase) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    /// <summary>
    /// Authorizes the card payment of a teleconsultation. The card token comes from the mobile app.
    /// </summary>
    [HttpPost("{id:long}/payment")]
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
}
