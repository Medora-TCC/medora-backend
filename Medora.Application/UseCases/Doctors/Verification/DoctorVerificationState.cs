using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Doctors.Verification;

public record DoctorVerificationState
{
    public DoctorStatus Status { get; init; }
    public DateTime? VerificationDate { get; init; }
}
