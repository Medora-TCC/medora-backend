using Medora.Application.Dtos.Verification;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DoctorVerificationRepository(AppDbContext context, IUnitOfWork unitOfWork) : IDoctorVerificationRepository
{
    public async Task<IReadOnlyCollection<Guid>> GetExpiredDoctorVerification(
        int batchSize,
        DateTime cutoffDate,
        DateTime staleCutoff,
        DateTime now,
        CancellationToken ct)
    {
        var pending = VerificationStatus.Pending;
        
        var pendingStatus   = VerificationStatus.Pending.ToString();

        await unitOfWork.BeginTransactionAsync(ct);

        var ids = await context.Database
            .SqlQuery<Guid>($"""
                             SELECT "Id" AS "Value"
                             FROM "Doctors"
                             WHERE ("VerificationDate" IS NULL OR "VerificationDate" < {cutoffDate})
                                 AND (
                                     "VerificationStatus" <> {pendingStatus}
                                     OR ("VerificationStatus" = {pendingStatus} AND "LastQueuedVerificationAt" < {staleCutoff})
                                 )
                             ORDER BY "VerificationDate" NULLS FIRST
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

    public async Task<DoctorVerificationData?> GetVerificationDataAsync(Guid id, CancellationToken ct)
    {
        return await context.Doctors
            .AsNoTracking()
            .AsSplitQuery()
            .Where(d => d.Id == id)
            .Select(d => new DoctorVerificationData(
                d.Id,
                d.Person.FullName,
                d.Status,
                d.ProfessionalRegistration,
                d.RqeDoctors.Select(r => new RqeVerificationItem(r.Specialty.Name, r.RqeCode)).ToList(),
                d.VerificationDate,
                d.VerificationStatus,
                d.LastQueuedVerificationAt))
            .FirstOrDefaultAsync(ct);
    }

    public async Task SaveVerificationResultAsync(Guid doctorId, DoctorStatus newStatus, DateTime timestamp,
        CancellationToken ct)
    {
        var rows = await context.Doctors
            .Where(d => d.Id == doctorId && d.VerificationStatus == VerificationStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.Status, newStatus)
                .SetProperty(d => d.VerificationDate, timestamp), ct);
    }
}