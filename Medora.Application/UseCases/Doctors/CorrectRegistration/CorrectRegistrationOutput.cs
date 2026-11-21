using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Doctors.CorrectRegistration;

public record CorrectRegistrationOutput(
    DoctorStatus DoctorStatus,
    VerificationStatus VerificationStatus,
    int CorrectionAttemptsLeft);