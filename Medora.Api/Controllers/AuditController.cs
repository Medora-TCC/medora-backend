using Medora.Api.Filters;
using Medora.Application.UseCases.Audit;
using Medora.Domain.Constants;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/admin/audit-entries")]
[Authorize(Policy = "Admin")]
public class AuditController(SearchAuditEntriesUseCase searchUseCase) : ControllerBase
{
    [HttpGet]
    [Audit(AuditProcesses.ViewAuditLog)]
    [ProducesResponseType(typeof(AuditPage), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuditPage>> Search(
        [FromQuery] DateTime? from, 
        [FromQuery] DateTime? to,
        [FromQuery] Guid? userId, 
        [FromQuery] string? process,
        [FromQuery] string? resourceType, 
        [FromQuery] string? resourceId,
        [FromQuery] AuditResult? result,
        [FromQuery] string? traceId,
        [FromQuery] string? Endpoint, 
        [FromQuery] string? HttpMethod,
        [FromQuery] int page = 1, 
        [FromQuery] int pageSize = 50)
    {
        return Ok(await searchUseCase.Execute(new AuditFilter(
            from, to, userId, process, resourceType, resourceId, result, traceId, Endpoint, HttpMethod, page, pageSize)));
    }

    [HttpGet("processes")]
    [ProducesResponseType(typeof(IReadOnlyList<AuditProcessInfo>), StatusCodes.Status200OK)]
    public IActionResult GetProcesses() => Ok(AuditProcessCatalog.All);
}