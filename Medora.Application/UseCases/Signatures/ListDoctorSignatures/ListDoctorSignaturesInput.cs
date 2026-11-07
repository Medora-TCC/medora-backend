using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Signatures.ListDoctorSignatures;

public record ListDoctorSignaturesInput(
    Guid UserId,
    SignatureStatus? Status = null,
    int Page = 1,
    int PageSize = 20
);
