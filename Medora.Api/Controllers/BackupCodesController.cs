using System.Security.Claims;
using Medora.Api.Contracts.BackupCode;
using Medora.Api.Extensions;
using Medora.Application.UseCases.UserBackupCodes.Create;
using Medora.Application.UseCases.UserBackupCodes.Use;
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
    UseBackupCodesUseCase useBackupCodesUseCase,
    IConfiguration config
) : ControllerBase
{
    // Endpoints:
    // Config → retorna lista de 10 recovery codes, (se usuário não possuir mais de 5 recovery codes válidos)?????
    // Use → valida recovery code e o inativa → retorna access token e refresh token, passa como mfa

    [HttpPost("create")]
    public async Task<ActionResult<CreateBackupCodesOutput>> CreateBackupCodes(
        [FromBody] CreateBackupCodesRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var output = await createBackupCodesUseCase.Create(new CreateMfaBackupsCodesInput(userId, request.MfaToken));

        return Ok(output);
    }

    [HttpPost("use")]
    [Authorize(Policy = "MfaOnly")]
    public async Task<ActionResult<UseBackupCodeOutput>> UseBackupCode([FromBody] UseBackupCodeRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var output = await useBackupCodesUseCase.Use(new UseBackupCodeInput(request.BackupCode, userId));

        var expirationHours = config.GetValue<int>("Jwt:RefreshTokenExpirationHours");
        
        Response.DeleteMfaIntermediateTokenCookie();
        Response.WriteRefreshTokenCookie(output.RefreshToken, expirationHours);
        
        return Ok(output);
    }
}