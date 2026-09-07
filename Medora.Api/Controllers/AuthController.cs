using System.Security.Claims;
using Medora.Application.UseCases.Auth.Login;
using Medora.Application.UseCases.Auth.Logout;
using Medora.Application.UseCases.Auth.RefreshToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController]
[EnableRateLimiting("Login")]
[Route("api/auth")]
public class AuthController(
    IConfiguration config,
    LoginUseCase loginUseCase,
    RefreshUseCase refreshUseCase,
    LogoutUseCase logoutUseCase) : ControllerBase
{
    // Função para registrar o refresh token nos cookies da response
    private void WriteRefreshTokenCookie(string tokenId)
    {
        Response.Cookies.Append("refresh-token", tokenId, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddHours(
                config.GetValue<int>("Jwt:RefreshTokenExpirationHours"))
        });
    }

    // Função para registrar o mfa token nos cookies da response
    private void WriteMfaTokenCookie(string token)
    {
        Response.Cookies.Append("mfa-auth", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddMinutes(15)
        });
    }

    // Função para deletar o refresh token dos cookies da response
    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete("refresh-token");
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginOutput>> Login([FromBody] LoginInput loginInput)
    {
        Request.Cookies.TryGetValue("trusted-device-id", out var deviceId);

        var (output, mfaToken) = await loginUseCase.Login(loginInput, deviceId ?? loginInput.DeviceId);

        if (mfaToken != null)
        {
            WriteMfaTokenCookie(mfaToken);

            var details = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "MFA necessário",
                Type = "mfa_required",
                Detail = "Credenciais aceitas, mas MFA necessário"
            };
            
            details.Extensions.Add("mfa_token", mfaToken);
            
            return StatusCode(StatusCodes.Status403Forbidden, details);
        }

        WriteRefreshTokenCookie(output!.RefreshToken);

        return Ok(output);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting("Refresh")]
    public async Task<ActionResult<RefreshOutput>> Refresh([FromBody] RefreshInput input)
    {
        Request.Cookies.TryGetValue("refresh-token", out var token);

        if (token == null && input.RefreshToken == null) throw new UnauthorizedAccessException();

        var output = await refreshUseCase.Refresh(token ?? input.RefreshToken!);
        
        DeleteRefreshTokenCookie();
        WriteRefreshTokenCookie(output.RefreshToken);

        return Ok(output);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        await logoutUseCase.Logout(new LogoutInput(userId));

        DeleteRefreshTokenCookie();

        return NoContent();
    }
}