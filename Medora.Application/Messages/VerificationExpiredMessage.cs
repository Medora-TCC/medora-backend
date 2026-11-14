namespace Medora.Application.Messages;

public record VerificationExpiredMessage(Guid MessageId, Guid DoctorId);