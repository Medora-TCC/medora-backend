using Medora.Api.Contracts;
using Medora.Api.Filters;
using Medora.Application.UseCases.Payouts;
using Medora.Application.UseCases.Payouts.Dtos;
using Medora.Domain.Constants;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Medora.Api.Controllers;

[Authorize(Policy = "Admin")]
[ApiController]
[Route("api/admin/payouts")]
public class AdminPayoutController(
    GeneratePayoutClosingsUseCase generateClosingsUseCase,
    PayoutClosingReviewUseCase closingReviewUseCase,
    PayoutHoldUseCase holdUseCase,
    GetPayoutsUseCase getPayoutsUseCase) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    /// <summary>
    /// Shows what each doctor would receive if the closings of the month (yyyy-MM) were generated now.
    /// </summary>
    [HttpGet("preview")]
    public async Task<ActionResult<List<PayoutPreviewItem>>> Preview([FromQuery] string month) =>
        Ok(await generateClosingsUseCase.Preview(PayoutRules.ParseMonth(month)));

    /// <summary>
    /// Lists past teleconsultations not completed by the doctor and the held payouts.
    /// </summary>
    [HttpGet("attention")]
    public async Task<ActionResult<List<PayoutAttentionItem>>> Attention() =>
        Ok(await getPayoutsUseCase.GetAttentionItems());

    /// <summary>
    /// Generates the closings of a finished month, awaiting approval.
    /// </summary>
    [HttpPost("closings")]
    [Audit(AuditProcesses.GeneratePayoutClosings, Critical = true)]
    public async Task<ActionResult<List<long>>> Generate([FromBody] GeneratePayoutClosingsRequest request) =>
        Ok(await generateClosingsUseCase.Generate(PayoutRules.ParseMonth(request.Month)));

    /// <summary>
    /// Lists closings, optionally filtered by month (yyyy-MM), status and doctor.
    /// </summary>
    [HttpGet("closings")]
    public async Task<ActionResult<List<PayoutClosingSummary>>> ListClosings(
        [FromQuery] string? month,
        [FromQuery] PayoutClosingStatus? status,
        [FromQuery] Guid? doctorId)
    {
        var referenceMonth = string.IsNullOrWhiteSpace(month) ? (DateOnly?)null : PayoutRules.ParseMonth(month);

        return Ok(await getPayoutsUseCase.ListClosings(referenceMonth, status, doctorId));
    }

    /// <summary>
    /// Gets a closing with its items.
    /// </summary>
    [HttpGet("closings/{id:long}")]
    public async Task<ActionResult<PayoutClosingDetail>> GetClosing(long id) =>
        Ok(await getPayoutsUseCase.GetClosing(id));

    /// <summary>
    /// Approves a closing pending approval.
    /// </summary>
    [HttpPost("closings/{id:long}/approve")]
    [Audit(AuditProcesses.ApprovePayoutClosing, ResourceType = "PayoutClosing", ResourceIdRouteKey = "id", Critical = true)]
    public async Task<IActionResult> Approve(long id)
    {
        await closingReviewUseCase.Approve(CurrentUserId, id);

        return NoContent();
    }

    /// <summary>
    /// Records the payment of an approved closing (simulated in the demonstration).
    /// </summary>
    [HttpPost("closings/{id:long}/paid")]
    [Audit(AuditProcesses.MarkPayoutClosingAsPaid, ResourceType = "PayoutClosing", ResourceIdRouteKey = "id", Critical = true)]
    public async Task<IActionResult> MarkAsPaid(long id, [FromBody] MarkPayoutClosingAsPaidRequest request)
    {
        await closingReviewUseCase.MarkAsPaid(CurrentUserId, id, request.PaidAt ?? DateTimeOffset.UtcNow, request.PaymentReference);

        return NoContent();
    }

    /// <summary>
    /// Discards a closing not paid yet; its items go back to the next closing.
    /// </summary>
    [HttpDelete("closings/{id:long}")]
    [Audit(AuditProcesses.DiscardPayoutClosing, ResourceType = "PayoutClosing", ResourceIdRouteKey = "id", Critical = true)]
    public async Task<IActionResult> Discard(long id)
    {
        await closingReviewUseCase.Discard(id);

        return NoContent();
    }

    /// <summary>
    /// Holds the payout of a teleconsultation, keeping it out of the closings.
    /// </summary>
    [HttpPost("appointments/{appointmentId:long}/hold")]
    [Audit(AuditProcesses.HoldPayout, ResourceType = "Appointment", ResourceIdRouteKey = "appointmentId", Critical = true)]
    public async Task<IActionResult> Hold(long appointmentId, [FromBody] HoldPayoutRequest request)
    {
        await holdUseCase.Hold(CurrentUserId, appointmentId, request.Reason);

        return NoContent();
    }

    /// <summary>
    /// Releases a held payout.
    /// </summary>
    [HttpDelete("appointments/{appointmentId:long}/hold")]
    [Audit(AuditProcesses.ReleaseHeldPayout, ResourceType = "Appointment", ResourceIdRouteKey = "appointmentId", Critical = true)]
    public async Task<IActionResult> Release(long appointmentId)
    {
        await holdUseCase.Release(appointmentId);

        return NoContent();
    }

}
