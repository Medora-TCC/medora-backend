using Medora.Application.Common.Extensions;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Communication;

namespace Medora.Application.UseCases.Mfa.InitiateMfa;

public class InitiateMfaUseCase(IUserQueries userQueries, IEmailDispatcherService emailDispatcherService)
{
    public async Task<OutputInitiateMfa> InitiateMfa(InitiateMfaInput input)
    {
        if (input.UserId == null)
            throw new UnauthorizedAccessException();
        
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(input.UserId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
        {
            return new OutputInitiateMfa(true, null);
        }
        
        var email = await userQueries.GetUserEmail(input.UserId);
        
        await emailDispatcherService.SendVerificationEmailAsync(input.UserId, email!, input.Action);

        return new OutputInitiateMfa(false, email);
    }
}