using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DoctorVerificationRepository(AppDbContext context, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyCollection<Guid>> GetExpiredDoctorVerification(
        int batchSize,
        DateTime cutoffDate,
        DateTime staleCutoff,
        DateTime now,
        CancellationToken ct)
    {
        var pending = VerificationStatus.Pending;

        await unitOfWork.BeginTransactionAsync(ct);

        var ids = await context.Database
            .SqlQuery<Guid>($"""
                             SELECT "Id" AS "Value"
                             FROM "Doctor"
                             WHERE "VerificationDate" < {cutoffDate}
                                 AND (
                                     "VerificationStatus" <> {pending}
                                     OR ("VerificationStatus" = {pending} AND "LastQueuedVerificationAt" < {staleCutoff})
                                 )
                             ORDER BY "VerificationDate"
                             LIMIT {batchSize}
                             FOR UPDATE SKIP LOCKED
                             """)
            .ToListAsync(ct);

        if (ids.Count == 0)
            return [];

        await context.Doctors
            .Where(d => ids.Contains(d.Id))
            .ExecuteUpdateAsync(setters => setters
                    .SetProperty(d => d.VerificationStatus, pending)
                    .SetProperty(d => d.LastQueuedVerificationAt, now),
                ct);

        await unitOfWork.CommitAsync(ct);

        return ids;
    }
}