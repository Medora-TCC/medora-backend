using System.Security.Claims;
using Medora.Api.Filters;
using Medora.Application.UseCases.Admin.Users;
using Medora.Application.UseCases.Admin.Users.Dtos;
using Medora.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

public record ChangeUserStatusRequest(bool IsActive);

[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = "Admin")]
public class AdminUsersController(
    ManageUserAccessUseCase manageUserAccess,
    SearchAdminUsersUseCase searchAdminUsers) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    [HttpGet]
    [Audit(AuditProcesses.ViewUsers)]
    public async Task<ActionResult<AdminUserPage>> Search(
        [FromQuery] string? search, [FromQuery] string? role, [FromQuery] bool? isActive,
        [FromQuery] bool onlyOnline = false,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25)
    {
        return Ok(await searchAdminUsers.Execute(new AdminUserFilter(search, role, isActive, onlyOnline, page, pageSize)));
    }

    [HttpPatch("{id:guid}/status")]
    [Audit(AuditProcesses.ChangeUserStatus, ResourceType = "User", ResourceIdRouteKey = "id", Critical = true)]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeUserStatusRequest request)
    {
        await manageUserAccess.SetActive(CurrentUserId, id, request.IsActive);
        return NoContent();
    }

    [HttpPost("{id:guid}/sessions/revoke")]
    [Audit(AuditProcesses.RevokeUserSessions, ResourceType = "User", ResourceIdRouteKey = "id", Critical = true)]
    public async Task<IActionResult> RevokeSessions(Guid id)
    {
        await manageUserAccess.RevokeSessions(id);
        return NoContent();
    }
}