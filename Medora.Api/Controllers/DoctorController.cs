using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.SearchNearby;
using Medora.Application.UseCases.Doctors.Register;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class DoctorController(
    RegisterDoctorUseCase registerDoctor,
    IDoctorQueries doctorQueries): ControllerBase
{

    [ProducesResponseType(typeof(DoctorRegistration), StatusCodes.Status200OK)]
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> RegisterDoctor([FromBody] DoctorRegistration dto)
    {

        var doctorResponse = await registerDoctor.Register(dto);

        return Ok(new
        {
            Message = "Médico cadastrado com sucesso!",
            Data = doctorResponse
        });
    }

    [ProducesResponseType(typeof(IReadOnlyList<DoctorProximityQuery>), StatusCodes.Status200OK)]
    [AllowAnonymous]
    [HttpGet("nearby")]
    public async Task<ActionResult<IReadOnlyList<DoctorProximityQuery>>> GetNearby(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] double radiusMeters)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude), "A latitude deve estar entre -90 e 90.");

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude), "A longitude deve estar entre -180 e 180.");

        if (!double.IsFinite(radiusMeters) || radiusMeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(radiusMeters), "O raio deve ser maior que zero.");

        var doctors = await doctorQueries.GetDoctorsNearby(latitude, longitude, radiusMeters);

        return Ok(doctors);
    }
}
