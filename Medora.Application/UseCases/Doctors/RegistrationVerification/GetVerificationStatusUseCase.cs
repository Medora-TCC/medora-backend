using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.Doctors.RegistrationVerification;

public class GetVerificationStatusUseCase(IDoctorVerificationRepository repository)
{
    public async Task<DoctorVerificationStatusOutput?> Execute(Guid userId, CancellationToken ct)
    {
        return await repository.GetStatusAsync(userId, ct);
    }
}