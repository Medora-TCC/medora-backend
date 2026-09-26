using System.Security.Claims;
using Medora.Api.Contracts.Mfa;
using Medora.Api.Extensions;
using Medora.Application.UseCases.Mfa.ConfigureAuthenticator;
using Medora.Application.UseCases.Mfa.InitiateMfa;
using Medora.Application.UseCases.Mfa.VerifyAuthenticator;
using Medora.Application.UseCases.Mfa.VerifyAuthMfa;
using Medora.Application.UseCases.Mfa.VerifyMfa;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController]
[EnableRateLimiting("Login")]
[Authorize]
[Route("api/mfa")]
public class MfaController(
    IConfiguration config,
    InitiateMfaUseCase initiateMfaUseCase,
    VerifyAuthenticatorUseCase verifyAuthenticatorUseCase,
    VerifyAuthMfaUseCase verifyAuthMfaUseCase,
    VerifyMfaUseCase verifyMfaUseCase,
    ConfigureAuthenticatorUseCase configureAuthenticatorUseCase
) : ControllerBase
{
    [HttpPost]
    // TODO: Criar política de acesso para esse endpoint
    [AllowAnonymous]
    public async Task<ActionResult<OutputInitiateMfa>> InitiateMfaProcess(InitiateMfaRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        var output = await initiateMfaUseCase.InitiateMfa(new InitiateMfaInput(userId, request.Action));

        return Ok(output);
    }

    [HttpPost("auth/verify")]
    [Authorize(Policy = "MfaOnly")]
    public async Task<ActionResult<VerifyAuthMfaOutput>> VerifyAuthMfaCode([FromBody] VerifyMfaRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userAgent = Request.Headers.UserAgent.ToString();
        var ipAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString();

        var output = await verifyAuthMfaUseCase.Verify(new VerifyAuthMfaInput(request.Code, request.RememberDevice,
            userId, userAgent, ipAddress));

        var expirationHours = config.GetValue<int>("Jwt:RefreshTokenExpirationHours");

        Response.DeleteMfaIntermediateTokenCookie();
        Response.WriteTrustedDeviceCookie(output.TrustedDeviceToken);
        Response.WriteRefreshTokenCookie(output.RefreshToken, expirationHours);

        return Ok(output);
    }

    [HttpPost("verify")]
    public async Task<ActionResult<VerifyMfaOutput>> VerifyMfaCode([FromBody] VerifyMfaRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var output = await verifyMfaUseCase.Verify(new VerifyMfaInput(request.Code, request.Action, userId));

        return Ok(output);
    }

    [HttpPost("config/authenticator")]
    public async Task<ActionResult<ConfigureAuthenticatorOutput>> ConfigureAuthenticatorApp()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var output = await configureAuthenticatorUseCase.ConfigureAuthenticator(userId);

        return Ok(output);
    }

    [HttpPost("config/authenticator/verify")]
    public async Task<IActionResult> VerifyAuthenticatorApp([FromBody] VerifyAuthenticatorRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        _ = await verifyAuthenticatorUseCase.VerifyAuthenticator(new VerifyAuthenticatorInput(request.Code, userId));

        return Ok();
    }
}