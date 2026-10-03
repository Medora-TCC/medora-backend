using Medora.Application.Common.Extensions;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Mfa.ValidEmail;

public class ValidateEmailUseCase(
    IUserRepository userRepository,
    IUserQueries userQueries,
    IJwtService jwtService,
    IRefreshTokenService refreshTokenService,
    IRedisService redisService)
{
    public async Task<MarkEmailAsVerifiedOutput> MarkEmailAsVerifiedAsync(Guid userId, string code, CancellationToken cancellationToken = default)
    {
        var storedCode = await redisService.GetAsync(Key(userId.ToString()))
            ?? throw new NotFoundException("Código expirado ou inexistente. Solicite um novo.");

        if (storedCode != code)
            throw new MfaValidationFailureException();

        if(!await redisService.KeyDeleteAsync(Key(userId.ToString())))
            throw new ArgumentException("Codigo invalido!");

        await userRepository.UpdateVerifyEmail(userId, cancellationToken);

        var role = await userQueries.GetUserRole(userId.ToString()) ?? throw new UnauthorizedAccessException();

        var accessToken = jwtService.GenerateAccessToken(userId.ToString(), role.RoleName);
        var refreshToken = await refreshTokenService.CreateAsync(userId.ToString());

        return new MarkEmailAsVerifiedOutput(userId, accessToken, refreshToken);
    }

    private string Key(string userId) => $"{MfaAction.EmailVerification.ToValue()}:{userId}";
}