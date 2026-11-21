using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Doctors.RegistrationVerification;

public record DoctorVerificationStatusOutput(
    DoctorStatus DoctorStatus,
    VerificationStatus VerificationStatus,
    DateTime? VerifiedAt);

public record RegistrationRetrySchedule(int Attempts, DateTime FirstInconclusiveAt, DateTime? NextAttemptAt);

