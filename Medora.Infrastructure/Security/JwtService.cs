using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Medora.Application.Interfaces.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using JwtRegisteredClaimNames = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames;

namespace Medora.Infrastructure.Security;

public class JwtService(IConfiguration config) : IJwtService
{
    public string GerarAcessToken(string userId)
    {
        var secret = config["Jwt:Secret"]!;
        var issuer = config["Jwt:Issuer"]!;
        var audience = config["Jwt:Audience"]!;
        int.TryParse(config["Jwt:AccessTokenExpirationMinutes"], out int expMinutes);
        
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // TODO: buscar permissões no banco de dados quando implementado e adicionar nas claims
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        
        var token = new JwtSecurityToken(issuer, audience, claims, expires: DateTime.Now.AddMinutes(expMinutes), signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}