using System.Security.Claims;
using Medora.Application.DTOs.Auth;
using Medora.Application.Interfaces.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController]
[EnableRateLimiting("Login")]
[Route("api/auth")]

public class AuthController(IJwtService jwt, IRefreshTokenService refreshToken, IConfiguration config) : ControllerBase
{
    
    private void EscreverRefreshTokenCookie(string tokenId)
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

    private void DeletarRefreshTokenCookie()
    {
        Response.Cookies.Delete("refreshToken");
    }
    
    [AllowAnonymous]
    [HttpPost("login")]
    // TODO: Adicionar LoginDTO
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        // TODO: Lógica

        return Ok();
    }
    
    [AllowAnonymous]
    [HttpPost("refresh")]
    // TODO: Adicionar RefreshDTO
    public async Task<IActionResult> Refresh([FromBody] RefreshDto dto)
    {
        // TODO: Lógica
        
        return Ok();
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await refreshToken.RevogarTodosAsync(userId);
        
        return NoContent();
    }
}