using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Mfa.InitiateMfa;

public class InitiateMfaUseCase(IUserQueries userQueries, SendVerificationEmailHelper verificationEmailHelper)
{
    public async Task<OutputInitiateMfa> InitiateMfa(string userId, string email)
    {
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(userId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
        {
            return new OutputInitiateMfa(true, null);
        }
        
        await verificationEmailHelper.SendAsync(userId, email, "mfa");

        return new OutputInitiateMfa(false, email);
    }
}