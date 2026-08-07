using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController]
[EnableRateLimiting("Login")]
[Authorize(Policy = "MfaOnly")]
[Route("api/mfa")]
public class MfaController : ControllerBase
{
    
}