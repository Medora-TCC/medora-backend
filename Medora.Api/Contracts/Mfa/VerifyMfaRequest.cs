using Medora.Domain.Enums;

namespace Medora.Api.Contracts.Mfa;

public record VerifyMfaRequest(string Code, bool RememberDevice, string? Action);