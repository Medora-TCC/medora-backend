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
    [HttpGet("daily")]
    public async Task<ActionResult<List<DailyScheduleSlotOutput>>> GetDailySchedule([FromQuery] Guid doctorId, [FromQuery] DateOnly date)
    {
        var output = await getDoctorDailyScheduleUseCase.GetDoctorDailySchedule(new GetDoctorDailyScheduleInput(doctorId, date));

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
