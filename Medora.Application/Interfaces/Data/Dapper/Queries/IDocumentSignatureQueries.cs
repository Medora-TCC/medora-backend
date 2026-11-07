using Medora.Application.UseCases.Signatures.ListDoctorSignatures;
using Medora.Domain.Enums;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IDocumentSignatureQueries
{
    Task<List<DoctorSignatureQuery>> ListDoctorSignatures(
        Guid doctorId,
        SignatureStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default);
}
