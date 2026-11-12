using Medora.Api.Contracts;
using Medora.Api.Filters;
using Medora.Application.UseCases.AppointmentIssues;
using Medora.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Medora.Api.Controllers;

[Authorize]
[ApiController]
public class AppointmentIssueController(
    ReportAppointmentIssueUseCase reportUseCase,
    ResolveAppointmentIssueUseCase resolveUseCase) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    /// <summary>
    /// Reports a problem with a paid teleconsultation, choosing a predefined reason. Holds the doctor's payout.
    /// </summary>
    [HttpPost("api/appointments/{id:long}/issue")]
    [Audit(AuditProcesses.ReportAppointmentIssue, ResourceType = "Appointment", ResourceIdRouteKey = "id")]
    [Authorize(Policy = "Patient")]
    public async Task<ActionResult<AppointmentIssueDto>> Report(long id, [FromBody] ReportAppointmentIssueRequest request) =>
        Ok(await reportUseCase.Report(CurrentUserId, id, request.Reason));

    /// <summary>
    /// Gets the logged patient's report for an appointment.
    /// </summary>
    [HttpGet("api/appointments/{id:long}/issue")]
    [Authorize(Policy = "Patient")]
    public async Task<ActionResult<AppointmentIssueDto>> GetMine(long id) =>
        Ok(await reportUseCase.GetMine(CurrentUserId, id));

    /// <summary>
    /// Rejects a report: releases the doctor's payout.
    /// </summary>
    [HttpPost("api/admin/appointment-issues/{issueId:long}/release")]
    [Audit(AuditProcesses.ReleasePayout, ResourceType = "AppointmentIssue", ResourceIdRouteKey = "issueId", Critical = true)]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> ReleasePayout(long issueId)
    {
        await resolveUseCase.ReleasePayout(CurrentUserId, issueId);

        return NoContent();
    }

    /// <summary>
    /// Accepts a report: refunds the patient through the payment gateway.
    /// </summary>
    [HttpPost("api/admin/appointment-issues/{issueId:long}/refund")]
    [Audit(AuditProcesses.RefundPayment, ResourceType = "AppointmentIssue", ResourceIdRouteKey = "issueId", Critical = true)]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> RefundPatient(long issueId)
    {
        await resolveUseCase.RefundPatient(CurrentUserId, issueId);

        return NoContent();
    }
}
