namespace Medora.Api.Contracts;

public record VerifyMfaRequest(string Code, bool RememberDevice);