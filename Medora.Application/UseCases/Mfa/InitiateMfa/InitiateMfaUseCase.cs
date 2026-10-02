using Medora.Application.Common.Extensions;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Domain.Enums;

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

        if (!Enum.TryParse<MfaAction>(input.Action, ignoreCase: true, out var action)
            || !Enum.IsDefined(action))
            throw new MfaIncorrectTokenException();

        var email = await userQueries.GetUserEmail(input.UserId);

        await emailDispatcherService.SendVerificationEmailAsync(input.UserId, email!, action);

        return new OutputInitiateMfa(false, email);
    }
}