using Medora.Domain.Enums;

namespace Medora.Application.Interfaces.ApplicationServices.Security;

public interface IMfaStepUpService
{
    Task<string> GenerateMfaStepUpTokenAsync(string userId, MfaAction action);
    Task<bool> VerifyMfaStepUpTokenAsync(string userId, string token, MfaAction action);
}