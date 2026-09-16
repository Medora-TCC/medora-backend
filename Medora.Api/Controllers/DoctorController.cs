using Medora.Application.UseCases.Doctors.Register;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class DoctorController(
    RegisterDoctorUseCase registerDoctor): ControllerBase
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
}
