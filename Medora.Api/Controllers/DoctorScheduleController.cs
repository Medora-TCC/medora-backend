using Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/doctors/availability")]
public class DoctorScheduleController(GetDoctorDailyScheduleUseCase getDoctorDailyScheduleUseCase) : ControllerBase
{
    [HttpGet("daily")]
    public async Task<ActionResult<List<DailyScheduleSlotOutput>>> GetDailySchedule([FromQuery] Guid doctorId, [FromQuery] DateOnly date)
    {
        var output = await getDoctorDailyScheduleUseCase.GetDoctorDailySchedule(new GetDoctorDailyScheduleInput(doctorId, date));

        return Ok(output);
    }

    [HttpDelete("daily/{id}")]
    public IActionResult DeleteSlot(long id)
    {
        return StatusCode(StatusCodes.Status501NotImplemented);
    }
}
