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
    private void WriteRefreshTokenCookie(string tokenId)
    {
        Response.Cookies.Append("refreshToken", tokenId, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(
                config.GetValue<int>("Jwt:RefreshTokenExpirationDays"))
        });
    }

    private void WriteMfaTokenCookie(string token)
    {
        Response.Cookies.Append("mfa_auth", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddMinutes(10)
        });
    }

    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete("refreshToken");
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginOutput>> Login([FromBody] LoginInput loginInput)
    {
        var (output, mfaToken) = await loginUseCase.Login(loginInput);

        if (mfaToken != null)
        {
            WriteMfaTokenCookie(mfaToken);
            return Accepted();
        }

        WriteRefreshTokenCookie(output!.RefreshToken);

        return Ok(output);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<RefreshOutput>> Refresh([FromBody] RefreshInput input)
    {
        Request.Cookies.TryGetValue("refreshToken", out var token);

        if (token == null) throw new UnauthorizedAccessException();

        var output = await refreshUseCase.Refresh(input, token);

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