using Medora.Application.Interfaces.Security;

namespace Medora.Application.UseCases.Auth.Login;
// TODO: UserRepository | IUserRepository
public class LoginUseCase(IJwtService jwtService, IRefreshTokenService refreshTokenService)
{
    public async Task<LoginOutput> Login(LoginInput input)
    {
        return new LoginOutput("a", "a");
    }
}