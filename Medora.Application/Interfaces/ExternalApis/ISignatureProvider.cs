using Medora.Application.Dtos.Signatures;

namespace Medora.Application.Interfaces.ExternalApis;

public interface ISignatureProvider
{
    string Name { get; }

    Task<SignatureSubmission> SubmitAsync(SignatureRequest request, CancellationToken cancellationToken);

    Task<SignedDocument?> TryRetrieveAsync(string externalId, CancellationToken cancellationToken);
}
