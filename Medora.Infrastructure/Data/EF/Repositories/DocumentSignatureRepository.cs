using System.Linq.Expressions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DocumentSignatureRepository(AppDbContext context) : IDocumentSignatureRepository
{
    public async Task AddAsync(DocumentSignature signature, CancellationToken cancellationToken) =>
        await context.DocumentSignatures.AddAsync(signature, cancellationToken);

    public Task<DocumentSignature?> GetByIdAsync(long id, CancellationToken cancellationToken) =>
        context.DocumentSignatures.FirstOrDefaultAsync(ds => ds.Id == id, cancellationToken);

    public Task<DocumentSignature?> GetForDoctorAsync(long id, Guid doctorId, CancellationToken cancellationToken) =>
        context.DocumentSignatures
            .Include(ds => ds.MedicalRecord)
            .Include(ds => ds.Prescription)
            .FirstOrDefaultAsync(ds => ds.Id == id &&
                ((ds.MedicalRecord != null && ds.MedicalRecord.DoctorId == doctorId) ||
                 (ds.Prescription != null && ds.Prescription.DoctorId == doctorId)), cancellationToken);

    public Task<DocumentSignature?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        context.DocumentSignatures.FirstOrDefaultAsync(ds => ds.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<DocumentSignature?> GetByPrescriptionIdAsync(long prescriptionId, CancellationToken cancellationToken) =>
        context.DocumentSignatures.FirstOrDefaultAsync(ds => ds.PrescriptionId == prescriptionId, cancellationToken);

    public Task<DocumentSignature?> GetByMedicalRecordIdAsync(long medicalRecordId, CancellationToken cancellationToken) =>
        context.DocumentSignatures.FirstOrDefaultAsync(ds => ds.MedicalRecordId == medicalRecordId, cancellationToken);

    public static Expression<Func<DocumentSignature, bool>> RequeueFilter(DateTimeOffset threshold) =>
        ds => ds.Status == SignatureStatus.Pending &&
              ds.ExternalEnvelopeId == null &&
              (ds.QueuedAt != null && (ds.LastAttemptAt == null || ds.QueuedAt > ds.LastAttemptAt)
                  ? ds.QueuedAt
                  : (ds.LastAttemptAt ?? ds.FrozenAt)) < threshold;

    public static Expression<Func<DocumentSignature, bool>> CollectFilter(
        DateTimeOffset threshold, DateTimeOffset abandonedBefore) =>
        ds => ds.ExternalEnvelopeId != null &&
              ds.Status != SignatureStatus.Signed &&
              ((ds.QueuedAt ?? ds.FrozenAt) == null || (ds.QueuedAt ?? ds.FrozenAt) >= abandonedBefore) &&
              (ds.Status == SignatureStatus.Submitted
                  ? ds.SubmittedAt < threshold
                  : (ds.LastAttemptAt ?? ds.FrozenAt) < threshold);

    public async Task<IReadOnlyList<DocumentSignature>> ListPendingWithoutEnvelopeAsync(TimeSpan olderThan, int limit, CancellationToken cancellationToken)
    {
        var threshold = DateTimeOffset.UtcNow - olderThan;

        return await context.DocumentSignatures
            .Where(RequeueFilter(threshold))
            .OrderBy(ds => ds.FrozenAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DocumentSignature>> ListAwaitingCollectionAsync(TimeSpan olderThan, TimeSpan abandonedAfter, int limit, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        return await context.DocumentSignatures
            .Where(CollectFilter(now - olderThan, now - abandonedAfter))
            .OrderBy(ds => ds.FrozenAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DocumentSignature>> ListPendingLongerThanAsync(TimeSpan olderThan, int limit, CancellationToken cancellationToken)
    {
        var threshold = DateTimeOffset.UtcNow - olderThan;

        return await context.DocumentSignatures
            .Where(ds => ds.Status != SignatureStatus.Signed &&
                         ds.Status != SignatureStatus.AwaitingDoctor &&
                         (ds.QueuedAt ?? ds.FrozenAt) < threshold)
            .OrderBy(ds => ds.FrozenAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
