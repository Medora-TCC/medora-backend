using Medora.Api.Contracts;
using Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailabilityRange;
using Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/doctors/availability")]
public class DoctorAvailabilityController(
    GetDoctorAvailableSlotsUseCase getDoctorAvailableSlotsUseCase,
    GetDoctorAvailabilityRangeUseCase getDoctorAvailabilityRangeUseCase) : ControllerBase
{
    [HttpGet("{doctorId:guid}/daily")]
    public async Task<ActionResult<List<AvailableSlotOutput>>> GetAvailableSlots(Guid doctorId, [FromQuery] DateOnly date, [FromQuery] AvailabilityType? type)
    {
        var output = await getDoctorAvailableSlotsUseCase.GetDoctorAvailableSlots(new GetDoctorAvailableSlotsInput(doctorId, date, type));

        return Ok(output);
    }

    [HttpGet("{doctorId:guid}/range")]
    public async Task<ActionResult<List<DayAvailabilityOutput>>> GetAvailabilityRange(Guid doctorId, [FromQuery] GetAvailabilityRangeRequest request)
    {
        var output = await getDoctorAvailabilityRangeUseCase.GetDoctorAvailabilityRange(
            new GetDoctorAvailabilityRangeInput(doctorId, request.From, request.To, request.Type));

        return Ok(output);
    }
}
