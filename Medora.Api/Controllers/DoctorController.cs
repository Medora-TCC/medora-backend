using Medora.Application.Interfaces.Onboarding;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class DoctorController(
    IDoctorService doctorService): ControllerBase
{

    //[ProducesResponseType(typeof(DoctorSummaryDto), StatusCodes.Status200OK)]
    //public async Task<IActionResult> RegisterDoctor([FromBody] DoctorRegistration dto)
    //{

    //    doctorService.Register(dto);
        
    //    return Ok("Doctor Registered successful");
    //}
}
