using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.Doctors.RegistrationVerification;

public class GetVerificationStatusUseCase(IDoctorVerificationRepository repository)
{
    public Task<DoctorVerificationStatusOutput?> Execute(Guid userId, CancellationToken ct) =>
        repository.GetStatusAsync(userId, ct);
}