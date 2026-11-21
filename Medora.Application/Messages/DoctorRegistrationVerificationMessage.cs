namespace Medora.Application.Messages;

public record DoctorRegistrationVerificationMessage(Guid MessageId, Guid DoctorId);