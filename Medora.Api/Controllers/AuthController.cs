using System.Security.Claims;
using Medora.Application.Interfaces.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

[ApiController]
[EnableRateLimiting("Login")]
[Route("api/auth")]
// [ValidateAntiForgeryToken] TODO: retirar 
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
    
    [HttpPost("login")]
    // TODO: Adicionar LoginDTO
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        // TODO: Lógica

        return Ok();
    }

    [HttpPost("refresh")]
    // TODO: Adicionar RefreshDTO
    public async Task<IActionResult> Refresh([FromBody] RefreshDTO dto)
    {
        // TODO: Lógica
        
        return Ok();
    }
    
    [Authorize]
    [HttpDelete("sessions")]
    public async Task<IActionResult> RevogarSessoes(string tokenId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var removido = await refreshToken.RevogarAsync(userId, tokenId);
        
        return removido ? NoContent() : NotFound();
    }
}