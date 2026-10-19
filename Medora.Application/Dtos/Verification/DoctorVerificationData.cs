using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.Dtos.Verification;

public record DoctorVerificationData(
    Guid Id,
    string FullName,
    DoctorStatus DoctorStatus,
    ICollection<ProfessionalRegistration> ProfessionalRegistration,
    ICollection<RqeDoctor> RqeDoctors,
    DateTime? VerificationDate,
    VerificationStatus VerificationStatus,
    DateTime? LastQueuedVerificationAt
);