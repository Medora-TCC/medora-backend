using System.Security.Claims;

namespace Medora.Application.Interfaces.Security;

public interface IJwtService
{
    string GerarAcessToken(string userId, string role = "user");
}