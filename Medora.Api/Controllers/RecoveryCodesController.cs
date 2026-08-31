using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/recovery-codes")]
[EnableRateLimiting("Refresh")]
[Authorize]
public class RecoveryCodesController : ControllerBase
{
    // Endpoints:
    // Config → retorna lista de 10 recovery codes, (se usuário não possuir mais de 5 recovery codes válidos)?????
    // Use → valida recovery code e o inativa → retorna access token e refresh token, redirecionando para fluxo de configuração/recuperação do app authenticator

    [HttpPost("create")]
    public async Task<IActionResult> CreateRecoveryCodes()
    {
        return Ok();
    }

    [HttpPost("use")]
    public async Task<IActionResult> UseRecoveryCode()
    {
        return Ok();
    }
}
