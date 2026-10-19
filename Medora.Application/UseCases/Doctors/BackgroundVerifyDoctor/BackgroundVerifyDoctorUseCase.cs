using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Doctors.BackgroundVerifyDoctor;

public class BackgroundVerifyDoctorUseCase(
    IDoctorVerificationRepository repository,
    ICouncilValidationService validationService
)
{
    public async Task Verify(Guid doctorId, CancellationToken cancellationToken)
    {
        var data = await repository.GetVerificationDataAsync(doctorId, cancellationToken);
        
        if (data is null || data.VerificationStatus != VerificationStatus.Pending)
            return;
        
        var registration = data.ProfessionalRegistration
            .FirstOrDefault(r => r.CouncilType == CouncilType.CRM);
        
        if (registration is null)
        {
            await repository.SaveVerificationResultAsync(
                doctorId, DoctorStatus.Rejected, DateTime.UtcNow, cancellationToken);
            return;
        }
        
        var apiInfo = await validationService.ValidateCrmAndRqeAsync(
            registration.CouncilNumber,
            data.FullName,
            registration.CouncilState,
            cancellationToken);

        var result = apiInfo switch
        {
            null => DoctorStatus.Rejected,
            { Situation: false } => DoctorStatus.Rejected, 
            _ => DoctorStatus.Approved
        };

        // TODO: comparar o nome do conselho com data.FullName (exige expor o nome em CrmRqeResponse)
        // TODO: comparar apiInfo.Rqes com data.RqeDoctors

        await repository.SaveVerificationResultAsync(doctorId, result, DateTime.UtcNow, cancellationToken);
    }
}