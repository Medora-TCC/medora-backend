using System.Security.Claims;

namespace Medora.Application.Interfaces.Security;

public interface IJwtService
{
    string GenerateAccessToken(string userId, string role = "user");
}