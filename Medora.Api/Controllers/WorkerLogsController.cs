using Medora.Api.Filters;
using Medora.Application.UseCases.WorkerLogs;
using Medora.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/admin/worker-logs")]
[Authorize(Policy = "Admin")]
public class WorkerLogsController(WorkerLogsUseCase workerLogsUseCase) : ControllerBase
{
    [HttpGet]
    [Audit(AuditProcesses.ViewWorkerLogs)]
    [ProducesResponseType(typeof(WorkerLogPage), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkerLogPage>> Search(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] string? level, [FromQuery] string? source, [FromQuery] string? eventType,
        [FromQuery] Guid? doctorId, [FromQuery] string? correlationId, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25)
    {
        return Ok(await workerLogsUseCase.Search(new WorkerLogFilter(
            from, to, level, source, eventType, doctorId, correlationId, search, page, pageSize)));
    }

    [HttpGet("{id:long}")]
    [Audit(AuditProcesses.ViewWorkerLogs, ResourceType = "WorkerEventLog", ResourceIdRouteKey = "id")]
    [ProducesResponseType(typeof(WorkerLogDetail), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkerLogDetail>> GetById(long id) =>
        Ok(await workerLogsUseCase.GetById(id));

    [HttpGet("filters")]
    [ProducesResponseType(typeof(WorkerLogFilterOptions), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkerLogFilterOptions>> GetFilterOptions() =>
        Ok(await workerLogsUseCase.GetFilterOptions());
}