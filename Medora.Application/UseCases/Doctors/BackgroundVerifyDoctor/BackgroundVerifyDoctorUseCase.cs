using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;

namespace Medora.Application.UseCases.Doctors.BackgroundVerifyDoctor;

public class BackgroundVerifyDoctorUseCase(
    IDoctorVerificationRepository repository,
    ICouncilValidationService  validationService
    )
{
    public async Task Verify(Guid doctorId, CancellationToken cancellationToken)
    {
        var data = await repository.GetVerificationDataAsync(doctorId, cancellationToken);
        
        if(data is null)
            throw new ArgumentNullException(nameof(data));
        
        
    }
}