using Medora.Domain.Enums;

namespace Medora.Api.Contracts.Mfa;

public record InitiateMfaRequest(MfaAction Action);