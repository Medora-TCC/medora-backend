using System.Security.Claims;
using Medora.Application.UseCases.Payouts;
using Medora.Application.UseCases.Payouts.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[Authorize(Policy = "Doctor")]
[ApiController]
[Route("api/payouts")]
public class PayoutController(GetPayoutsUseCase getPayoutsUseCase) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    /// <summary>
    /// Gets the logged doctor's statement ("Meus ganhos").
    /// </summary>
    [HttpGet("me")]
    public async Task<ActionResult<PayoutStatement>> GetMine() =>
        Ok(await getPayoutsUseCase.GetDoctorStatement(CurrentUserId));

    /// <summary>
    /// Gets one of the logged doctor's closings with its items.
    /// </summary>
    [HttpGet("me/closings/{id:long}")]
    public async Task<ActionResult<PayoutClosingDetail>> GetMyClosing(long id) =>
        Ok(await getPayoutsUseCase.GetDoctorClosing(CurrentUserId, id));
}
