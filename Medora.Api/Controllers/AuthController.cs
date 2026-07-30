using System.Security.Claims;
using Medora.Application.UseCases.Auth.Login;
using Medora.Application.UseCases.Auth.Logout;
using Medora.Application.UseCases.Auth.RefreshToken;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController]
[EnableRateLimiting("Login")]
[Route("api/auth")]

public class AuthController(IConfiguration config, LoginUseCase loginUseCase, RefreshTokenUseCase refreshTokenUseCase, LogoutUseCase logoutUseCase) : ControllerBase
{
    
    private void WriteRefreshTokenCookie(string tokenId)
    {
        Response.Cookies.Append("refreshToken", tokenId, new CookieOptions
        {
            HttpOnly  = true,               
            Secure    = true,               
            SameSite  = SameSiteMode.Strict,
            Expires   = DateTimeOffset.UtcNow.AddDays(
                config.GetValue<int>("Jwt:RefreshTokenExpirationDays"))
        });
    }

    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete("refreshToken");
    }
    
    [AllowAnonymous]
    [HttpPost("login")]
    // TODO: Adicionar LoginDTO
    public async Task<ActionResult<LoginOutput>> Login([FromBody] LoginInput loginInput)
    {
        // TODO: Lógica
        var output = await loginUseCase.Login(loginInput);

        WriteRefreshTokenCookie(output.RefreshToken);
        
        return Ok(output);
    }
    
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        Request.Cookies.TryGetValue("refreshToken", out var token);

        if (token == null)
        {
            throw new UnauthorizedAccessException();
        }
        
        return Ok();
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