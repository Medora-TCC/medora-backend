using System.Security.Claims;
using Medora.Api.Contracts.RecoveryCode;
using Medora.Application.UseCases.RecoveryCodes.Create;
using Medora.Application.UseCases.RecoveryCodes.Use;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/recovery-codes")]
[EnableRateLimiting("Refresh")]
[Authorize]
public class RecoveryCodesController(
    CreateRecoveryCodesUseCase createRecoveryCodesUseCase,
    UseRecoveryCodesUseCase useRecoveryCodesUseCase
    ) : ControllerBase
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
    public async Task<IActionResult> UseRecoveryCode([FromBody] UseRecoveryCodeRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        
        var output = await useRecoveryCodesUseCase.Use(new UseRecoveryCodeInput(request.RecoveryCode, userId));
        
        return Ok(output);
    }
}
