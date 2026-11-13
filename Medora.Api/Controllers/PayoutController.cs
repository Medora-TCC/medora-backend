using Medora.Api.Contracts;
using Medora.Api.Filters;
using Medora.Application.UseCases.Payouts;
using Medora.Application.UseCases.Payouts.Dtos;
using Medora.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Medora.Api.Controllers;

[Authorize(Policy = "Doctor")]
[ApiController]
[Route("api/payouts")]
public class PayoutController(GetPayoutsUseCase getPayoutsUseCase, DoctorPixKeyUseCase pixKeyUseCase) : ControllerBase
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

    /// <summary>
    /// Gets the logged doctor's Pix key. Answers 204 when not registered yet.
    /// </summary>
    [HttpGet("me/pix-key")]
    public async Task<ActionResult<DoctorPixKey>> GetMyPixKey()
    {
        var pixKey = await pixKeyUseCase.Get(CurrentUserId);

        return pixKey is null ? NoContent() : Ok(pixKey);
    }

    /// <summary>
    /// Registers or replaces the logged doctor's Pix key.
    /// </summary>
    [HttpPut("me/pix-key")]
    [Audit(AuditProcesses.UpdatePixKey, Critical = true)]
    public async Task<ActionResult<DoctorPixKey>> SaveMyPixKey([FromBody] SavePixKeyRequest request) =>
        Ok(await pixKeyUseCase.Save(CurrentUserId, request.Type, request.Key));
}
