using System.Security.Claims;
using Medora.Api.Contracts;
using Medora.Application.UseCases.DoctorSchedule.CreateBlock;
using Medora.Application.UseCases.DoctorSchedule.CreateRecurringSchedule;
using Medora.Application.UseCases.DoctorSchedule.CreateSpecificAvailability;
using Medora.Application.UseCases.DoctorSchedule.DeactivateRecurringSchedule;
using Medora.Application.UseCases.DoctorSchedule.DeactivateSpecificAvailability;
using Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;
using Medora.Application.UseCases.DoctorSchedule.RemoveBlock;
using Medora.Application.UseCases.DoctorSchedule.UpdateRecurringSchedule;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[Authorize]
[Route("api/doctors/availability")]
public class DoctorScheduleController(
    GetDoctorDailyScheduleUseCase getDoctorDailyScheduleUseCase,
    CreateRecurringScheduleUseCase createRecurringScheduleUseCase,
    CreateBlockUseCase createBlockUseCase,
    RemoveBlockUseCase removeBlockUseCase,
    UpdateRecurringScheduleUseCase updateRecurringScheduleUseCase,
    CreateSpecificAvailabilityUseCase createSpecificAvailabilityUseCase,
    DeactivateRecurringScheduleUseCase deactivateRecurringScheduleUseCase,
    DeactivateSpecificAvailabilityUseCase deactivateSpecificAvailabilityUseCase) : ControllerBase
{
    // TODO: acho que isso vai parar em outro lugar dps, mas por agora deixa aqui
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    [HttpGet("daily")]
    public async Task<ActionResult<List<DailyScheduleSlotOutput>>> GetDailySchedule([FromQuery] DateOnly date)
    {
        var output = await getDoctorDailyScheduleUseCase.GetDoctorDailySchedule(new GetDoctorDailyScheduleInput(CurrentUserId, date));

        return Ok(output);
    }

    [HttpPost("recurring")]
    public async Task<ActionResult<CreateRecurringScheduleOutput>> CreateRecurringSchedule([FromBody] CreateRecurringScheduleRequest request)
    {
        var output = await createRecurringScheduleUseCase.CreateRecurringSchedule(
            new CreateRecurringScheduleInput(
                CurrentUserId,
                request.SlotDurationMinutes,
                request.RecurrenceStartDate,
                request.RecurrenceEndDate,
                request.TimeZoneId,
                request.Shifts));

        return Ok(output);
    }

    [HttpPost("specific")]
    public async Task<ActionResult<CreateSpecificAvailabilityOutput>> CreateSpecificAvailability([FromBody] CreateSpecificAvailabilityRequest request)
    {
        var output = await createSpecificAvailabilityUseCase.CreateSpecificAvailability(new CreateSpecificAvailabilityInput(
            CurrentUserId,
            request.Date,
            request.StartTime,
            request.EndTime,
            request.SlotDurationMinutes,
            request.Type,
            request.TimeZoneId));

        return Ok(output);
    }

    [HttpPost("blocks")]
    public async Task<ActionResult<CreateBlockOutput>> CreateBlock([FromBody] CreateBlockRequest request)
    {
        var output = await createBlockUseCase.CreateBlock(new CreateBlockInput(CurrentUserId, request.Date, request.StartTime, request.EndTime, request.TimeZoneId));

        return Ok(output);
    }

    [HttpPut("recurring/{id:long}")]
    public async Task<ActionResult<UpdateRecurringScheduleOutput>> UpdateRecurringSchedule(long id, [FromBody] UpdateRecurringScheduleRequest request)
    {
        var output = await updateRecurringScheduleUseCase.UpdateRecurringSchedule(new UpdateRecurringScheduleInput(
            CurrentUserId,
            id,
            request.EffectiveFrom,
            request.StartTime,
            request.EndTime,
            request.SlotDurationMinutes,
            request.Type,
            request.RecurrenceEndDate,
            request.TimeZoneId));

        return Ok(output);
    }

    [HttpPost("recurring/{id:long}/deactivate")]
    public async Task<ActionResult<DeactivateRecurringScheduleOutput>> DeactivateRecurringSchedule(long id, [FromBody] DeactivateRecurringScheduleRequest request)
    {
        var output = await deactivateRecurringScheduleUseCase.DeactivateRecurringSchedule(
            new DeactivateRecurringScheduleInput(CurrentUserId, id, request.EffectiveFrom));

        return Ok(output);
    }

    [HttpPost("specific/{id:long}/deactivate")]
    public async Task<IActionResult> DeactivateSpecificAvailability(long id)
    {
        await deactivateSpecificAvailabilityUseCase.DeactivateSpecificAvailability(
            new DeactivateSpecificAvailabilityInput(CurrentUserId, id));

        return NoContent();
    }

    [HttpDelete("blocks/{id:long}")]
    public async Task<IActionResult> RemoveBlock(long id)
    {
        await removeBlockUseCase.RemoveBlock(new RemoveBlockInput(CurrentUserId, id));

        return NoContent();
    }
}
