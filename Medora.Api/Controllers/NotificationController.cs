using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Medora.Application.UseCases.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize(Policy = "StandardAccess")]
public class NotificationController(NotificationsUseCase notifications) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    /// <summary>Avisos do usuário logado, do mais recente para o mais antigo, e quantos ainda não foram lidos.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(NotificationListOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationListOutput>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await notifications.List(CurrentUserId, page, pageSize));

    [HttpPatch("{id:long}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(long id)
    {
        await notifications.MarkRead(CurrentUserId, id);
        return NoContent();
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead()
    {
        await notifications.MarkAllRead(CurrentUserId);
        return NoContent();
    }

    /// <summary>Cadastra o celular para receber push (token do expo-notifications).</summary>
    [HttpPut("push-devices")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RegisterDevice([FromBody] PushDeviceRequest request)
    {
        await notifications.RegisterDevice(CurrentUserId, request.Token, request.Platform);
        return NoContent();
    }

    /// <summary>Tira o celular do push. O app chama no logout.</summary>
    [HttpDelete("push-devices")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UnregisterDevice([FromBody] PushDeviceRequest request)
    {
        await notifications.UnregisterDevice(CurrentUserId, request.Token);
        return NoContent();
    }
}

public record PushDeviceRequest(
    [Required, MaxLength(200)] string Token,
    [Required, RegularExpression("^(android|ios)$")] string Platform);
