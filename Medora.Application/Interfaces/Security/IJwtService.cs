namespace Medora.Application.Interfaces.Security;

public interface IJwtService
{
    string GerarAcessToken(string userId);
}