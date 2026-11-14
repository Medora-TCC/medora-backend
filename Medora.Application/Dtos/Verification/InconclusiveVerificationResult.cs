namespace Medora.Application.Dtos.Verification;

public record InconclusiveVerificationResult(int Attempts, DateTime FirstInconclusiveAt, DateTime NextAttemptAt);
