namespace Medora.Application.UseCases.Mfa.InitiateMfa;

public record OutputInitiateMfa(bool UseAuthenticationApp, string? SentTo);