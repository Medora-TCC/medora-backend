using Medora.Application.Interfaces.ExternalApis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Authorize(Roles = "DOCTOR,ADMIN")]
[Route("signatures/health")]
[Route("api/signatures/health")]
public class SignatureHealthController(ISignatureServiceHealth health) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var state = health.Current;

        return Ok(new
        {
            state = state.ToString(),
            canIssuePrescription = state == SignatureServiceState.Healthy
        });
    }
}
