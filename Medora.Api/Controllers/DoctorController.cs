using Medora.Application.UseCases.Doctors.Register;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class DoctorController(
    RegisterDoctorUseCase registerDoctor): ControllerBase
{

    [ProducesResponseType(typeof(DoctorRegistration), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegisterDoctor([FromBody] DoctorRegistration dto)
    {

        await registerDoctor.Register(dto);

        return Ok("Doctor Registered successful");
    }
}
