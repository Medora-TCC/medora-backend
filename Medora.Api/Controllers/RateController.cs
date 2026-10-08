using Medora.Application.UseCases.Rates.RateUpdateOrRegister;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


namespace Medora.Api.Controllers;


[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class RateController(
    UpdateOrRegisterRateUseCase updateOrRegisterRateUseCase) : ControllerBase
{
    [HttpPut("me/ratings/{doctorId:guid}")]
    [Authorize(Roles = "PATIENT")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RateDoctor(Guid doctorId, [FromBody] RateDoctorRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await updateOrRegisterRateUseCase.Execute(Guid.Parse(userId), doctorId, request.RatePoint);

        return NoContent();
    }
}
