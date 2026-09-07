using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public record VerifyMfaInput(string Code, MfaAction Action, string? UserId);