using Medora.Application.UseCases.Specialties.ListSpecialties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class SpecialtyController(ListSpecialtiesUseCase listSpecialties) : ControllerBase
{
    [ProducesResponseType(typeof(List<SpecialtyOutput>), StatusCodes.Status200OK)]
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<List<SpecialtyOutput>>> List()
    {
        var output = await listSpecialties.ListSpecialties();

        return Ok(output);
    }
}
