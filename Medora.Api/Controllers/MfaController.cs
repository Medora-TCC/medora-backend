using System.Security.Claims;
using Medora.Application.UseCases.Mfa.InitiateMfa;
using Medora.Application.UseCases.Mfa.VerifyMfa;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController] 
[EnableRateLimiting("Login")]
[Authorize(Policy = "MfaOnly")]
[Route("api/mfa")]
public class MfaController(InitiateMfaUseCase initiateMfaUseCase, VerifyAuthMfaUseCase verifyAuthMfaUseCase, VerifyMfaUseCase verifyMfaUseCase, IConfiguration config) : ControllerBase
{
    // Função para registrar o token de confiança do dispositivo nos cookies da response
    private void WriteTrustedDeviceCookie(string tokenId)
    {
        Response.Cookies.Append("trusted-device-id", tokenId, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
        });
    }
    
    // Função para registrar o refresh token nos cookies da response
    private void WriteRefreshTokenCookie(string tokenId)
    {
        Response.Cookies.Append("refresh-token", tokenId, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddHours(
                config.GetValue<int>("Jwt:RefreshTokenExpirationHours"))
        });
    }
    
    private void DeleteMfaIntermediateTokenCookie()
    {
        Response.Cookies.Delete("mfa-auth");
    }
    
    [HttpPost]
    public async Task<ActionResult<OutputInitiateMfa>> InitiateMfaProcess()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();
        var email = User.FindFirstValue(ClaimTypes.Email) ?? throw new UnauthorizedAccessException();
        
        var output = await initiateMfaUseCase.InitiateMfa(userId, email);
        
        return Ok(output);
    }

    [HttpPost("auth/verify")]
    public async Task<ActionResult<VerifyAuthMfaOutput>> VerifyAuthMfaCode([FromBody] VerifyMfaInput input)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();
        var userAgent = Request.Headers.UserAgent.ToString();
        var ipAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString();
        
        var output = await verifyAuthMfaUseCase.Verify(input, userId, userAgent, ipAddress);

        if (output.TrustedDeviceToken is not null)
        {
            WriteTrustedDeviceCookie(output.TrustedDeviceToken);
        }  
        
        DeleteMfaIntermediateTokenCookie();
        WriteRefreshTokenCookie(output.RefreshToken);
        
        return Ok(output);
    }
    
    
    [HttpPost("verify")]
    [Authorize(Policy = "StandardAccess")]
    public async Task<IActionResult> VerifyMfaCode([FromBody] VerifyMfaInput input)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();

        var output = await verifyMfaUseCase.Verify(input, userId);
        
        return Ok();
    }
}