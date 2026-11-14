using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/telemedicine")]

public class TelemedicineController : ControllerBase
{
    [HttpGet("ice-servers")]
    public IActionResult GetIceServers()
    {
        var iceServers = new[]
        {
            new { urls = new[] { "stun:stun.l.google.com:19302" } },
        };

        return Ok(iceServers);
    }
}