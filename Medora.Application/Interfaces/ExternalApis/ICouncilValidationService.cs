using Medora.Application.UseCases.Doctors.Register.CrmRqeData;

namespace Medora.Application.Interfaces.ExternalApis;

public interface ICouncilValidationService
{
    Task<CrmRqeResponse?> ValidateCrmAndRqeAsync(
        string inscription,
        string name,
        string uf,
        CancellationToken cancellationToken = default);

    Task<CouncilLookupResult> LookupAsync(
        string inscription,
        string name,
        string uf,
        CancellationToken cancellationToken = default);
}