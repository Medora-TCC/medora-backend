using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IDocumentSignatureRepository
{
    Task AddAsync(DocumentSignature signature, CancellationToken cancellationToken);

    Task<DocumentSignature?> GetByIdAsync(long id, CancellationToken cancellationToken);

    Task<DocumentSignature?> GetForDoctorAsync(long id, Guid doctorId, CancellationToken cancellationToken);

    Task<DocumentSignature?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);

    Task<DocumentSignature?> GetByPrescriptionIdAsync(long prescriptionId, CancellationToken cancellationToken);

    Task<DocumentSignature?> GetByMedicalRecordIdAsync(long medicalRecordId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DocumentSignature>> ListPendingWithoutEnvelopeAsync(TimeSpan olderThan, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<DocumentSignature>> ListAwaitingCollectionAsync(TimeSpan olderThan, TimeSpan abandonedAfter, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<DocumentSignature>> ListPendingLongerThanAsync(TimeSpan olderThan, int limit, CancellationToken cancellationToken);
}
