using System.Security.Claims;
using Medora.Api.Contracts.BackupCode;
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
public class BackupCodesController(
    CreateBackupCodesUseCase createBackupCodesUseCase,
    UseBackupCodesUseCase useBackupCodesUseCase
    ) : ControllerBase
{
    // Endpoints:
    // Config → retorna lista de 10 recovery codes, (se usuário não possuir mais de 5 recovery codes válidos)?????
    // Use → valida recovery code e o inativa → retorna access token e refresh token, passa como mfa

    [HttpPost("create")]
    public async Task<IActionResult> CreateRecoveryCodes()
    {
        return Ok();
    }

    [HttpPost("use")]
    [Authorize(Policy = "MfaOnly")]
    public async Task<ActionResult<UseBackupCodeOutput>> UseRecoveryCode([FromBody] UseBackupCodeRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        
        var output = await useBackupCodesUseCase.Use(new UseBackupCodeInput(request.BackupCode, userId));
        
        
        
        return Ok(output);
    }
}
