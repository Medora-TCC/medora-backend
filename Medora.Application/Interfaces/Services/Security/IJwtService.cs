using System.Security.Claims;

namespace Medora.Application.Interfaces.Services.Security;

public interface IJwtService
{
    string GenerateAccessToken(string userId, string role = "user");

    string GenerateMfaIntermediateToken(string userId, string email);
}