using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Auth.Login;

public class LoginUseCase(IJwtService jwtService, IRefreshTokenService refreshTokenService, IHashService hashService, IUserQueries userQueries)
{
    public async Task<LoginOutput> Login(LoginInput input)
    {
        var credentials = await userQueries.GetUserCredentials(input.Email) ?? throw new UnauthorizedAccessException();

        if (!hashService.VerifyPassword(credentials.HashedPassword, input.Password))
        {
            throw new UnauthorizedAccessException();
        }

        var role = await userQueries.GetUserRole(credentials.Id);

        var accessToken = jwtService.GenerateAccessToken(credentials.Id, role?.RoleName!);
        var refreshToken = await refreshTokenService.CreateAsync(credentials.Id);
        
        return new LoginOutput(accessToken, refreshToken);
    }
}