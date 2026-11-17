using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Medora.Application.Interfaces.Services.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using JwtRegisteredClaimNames = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames;

namespace Medora.Infrastructure.Security;

public class JwtService(IConfiguration config) : IJwtService
{
    public string GenerateAccessToken(string userId, string role = "user")
    {
        var secret = config["Jwt:Secret"]!;
        var issuer = config["Jwt:Issuer"]!;
        var audience = config["Jwt:Audience"]!;
        int.TryParse(config["Jwt:AccessTokenExpirationMinutes"], out int expMinutes);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
        new Claim(ClaimTypes.NameIdentifier, userId),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim(ClaimTypes.Role, role)
    };

        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(issuer, audience, claims,
            notBefore: now,
            expires: now.AddMinutes(expMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateMfaIntermediateToken(string userId, string email)
    {
        var secret = config["Jwt:Secret"]!;
        var issuer = config["Jwt:Issuer"]!;
        var audience = config["Jwt:Audience"]!;
        var expMinutes = 15;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
        new Claim(ClaimTypes.NameIdentifier, userId),
        new Claim(ClaimTypes.Email, email),
        new Claim("MfaScope", "Intermediate"),
    };

        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(issuer, audience, claims,
            notBefore: now,
            expires: now.AddMinutes(expMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}