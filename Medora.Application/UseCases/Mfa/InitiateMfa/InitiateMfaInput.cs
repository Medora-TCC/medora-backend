using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Mfa.InitiateMfa;

public record InitiateMfaInput(String? UserId, string? Action);