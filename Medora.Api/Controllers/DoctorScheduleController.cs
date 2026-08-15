using System.Security.Claims;
using Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;
using Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/doctors/availability")]
public class DoctorScheduleController(
    GetDoctorDailyScheduleUseCase getDoctorDailyScheduleUseCase,
    GetDoctorAvailableSlotsUseCase getDoctorAvailableSlotsUseCase) : ControllerBase
{
    // TODO: acho que isso vai parar em outro lugar dps, mas por agora deixa aqui
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    /// <summary>
    /// Endpoint para o <strong>MÉDICO</strong> saber do seu dia.
    /// </summary>
    [HttpGet("daily")]
    public async Task<ActionResult<List<DailyScheduleSlotOutput>>> GetDailySchedule([FromQuery] DateOnly date)
    {
        var output = await getDoctorDailyScheduleUseCase.GetDoctorDailySchedule(new GetDoctorDailyScheduleInput(CurrentUserId, date));

        return Ok(output);
    }

    /// <summary>
    /// Horários livres de um médico, para o <strong>PACIENTE</strong>.
    /// </summary>
    [HttpGet("{doctorId:guid}/daily")]
    public async Task<ActionResult<List<AvailableSlotOutput>>> GetAvailableSlots(Guid doctorId, [FromQuery] DateOnly date, [FromQuery] AvailabilityType? type)
    {
        var output = await getDoctorAvailableSlotsUseCase.GetDoctorAvailableSlots(new GetDoctorAvailableSlotsInput(doctorId, date, type));

        return Ok(output);
    }

    [HttpDelete("daily/{id}")]
    public IActionResult DeleteSlot(long id)
    {
        return StatusCode(StatusCodes.Status501NotImplemented);
    }
}
