using Medora.Application.Dtos.Verification;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.Doctors.RegistrationVerification;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DoctorVerificationRepository(AppDbContext context, IUnitOfWork unitOfWork)
    : IDoctorVerificationRepository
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
                             WHERE "AwaitingFirstVerification" = FALSE
                                 AND (
                                     ("NextVerificationAttemptAt" IS NULL
                                         AND ("VerificationDate" IS NULL OR "VerificationDate" < {cutoffDate}))
                                     OR "NextVerificationAttemptAt" <= {now}
                                 )
                                 AND (
                                     "VerificationStatus" <> {pendingStatus}
                                     OR ("VerificationStatus" = {pendingStatus} AND "LastQueuedVerificationAt" < {staleCutoff})
                                 )
                             ORDER BY COALESCE("NextVerificationAttemptAt", "VerificationDate") NULLS FIRST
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

    public async Task SaveConclusiveResultAsync(Guid doctorId, DoctorStatus newStatus, DateTime now,
        CancellationToken ct)
    {
        var doctor = await FindPendingAsync(doctorId, ct);

        if (doctor is null)
            return;

        doctor.RegisterConclusiveVerification(newStatus, now);
        await context.SaveChangesAsync(ct);
    }

    public async Task<InconclusiveVerificationResult?> SaveInconclusiveResultAsync(Guid doctorId, DateTime now,
        CancellationToken ct)
    {
        var doctor = await FindPendingAsync(doctorId, ct);

        if (doctor is null)
            return null;

        doctor.RegisterInconclusiveVerification(now);
        await context.SaveChangesAsync(ct);

        return new InconclusiveVerificationResult(
            doctor.InconclusiveVerificationAttempts,
            doctor.FirstInconclusiveVerificationAt!.Value,
            doctor.NextVerificationAttemptAt!.Value);
    }

    // Só grava o resultado se a verificação ainda estiver em andamento, para que uma mensagem duplicada
    // não sobrescreva um resultado já registrado.
    private Task<Doctor?> FindPendingAsync(Guid doctorId, CancellationToken ct) =>
        context.Doctors.FirstOrDefaultAsync(
            d => d.Id == doctorId && d.VerificationStatus == VerificationStatus.Pending, ct);
    
    public Task<Doctor?> GetForVerificationAsync(Guid doctorId, CancellationToken ct) =>
        context.Doctors
            .Include(d => d.Person)
            .ThenInclude(p => p.User)
            .Include(d => d.ProfessionalRegistration)
            .Include(d => d.RqeDoctors)   // para não duplicar RQEs quando o médico reenvia a correção
            .FirstOrDefaultAsync(d => d.Id == doctorId && d.AwaitingFirstVerification, ct);
    
    public Task<Doctor?> GetForCorrectionAsync(Guid userId, CancellationToken ct) =>
        context.Doctors
            .Include(d => d.Person)
            .Include(d => d.ProfessionalRegistration)
            .FirstOrDefaultAsync(d => d.Person.User.Id == userId, ct);

    public async Task<IReadOnlyList<Guid>> ClaimRegistrationsToEnqueueAsync(
        int batchSize, DateTime now, DateTime staleCutOff, CancellationToken ct)
    {
        var pending = VerificationStatus.Pending;
        var pendingStatus = VerificationStatus.Pending.ToString();
        var inconclusiveStatus = VerificationStatus.Inconclusive.ToString();

        await unitOfWork.BeginTransactionAsync(ct);
        
        var ids = await context.Database
            .SqlQuery<Guid>($"""
                             SELECT "Id" AS "Value"
                             FROM "Doctors"
                             WHERE "AwaitingFirstVerification" = TRUE
                                 AND (
                                     ("VerificationStatus" = {inconclusiveStatus} AND "NextVerificationAttemptAt" <= {now})
                                     OR ("VerificationStatus" = {pendingStatus} AND "LastQueuedVerificationAt" < {staleCutOff})
                                 )
                             ORDER BY COALESCE("NextVerificationAttemptAt", "LastQueuedVerificationAt")
                             LIMIT {batchSize}
                             FOR UPDATE SKIP LOCKED
                             """)
            .ToListAsync(ct);

        if (ids.Count > 0)
        {
            await context.Doctors
                .Where(d => ids.Contains(d.Id))
                .ExecuteUpdateAsync(setters => setters
                        .SetProperty(d => d.VerificationStatus, pending)
                        .SetProperty(d => d.LastQueuedVerificationAt, now),
                    ct);
        }

        await unitOfWork.CommitAsync(ct);

        return ids;
    }
    
    public async Task<DoctorVerificationStatusOutput?> GetStatusAsync(Guid userId, CancellationToken ct)
    {
        return await context.Doctors
            .AsNoTracking()
            .Where(d => d.Person.User.Id == userId)
            .Select(d => new DoctorVerificationStatusOutput(
                d.Status,
                d.VerificationStatus,
                d.VerificationDate,
                d.VerificationRejectionReason,
                d.ProfessionalRegistration
                    .Where(r => r.CouncilType == CouncilType.CRM)
                    .Select(r => r.CouncilNumber).FirstOrDefault(),
                d.ProfessionalRegistration
                    .Where(r => r.CouncilType == CouncilType.CRM)
                    .Select(r => r.CouncilState).FirstOrDefault(),
                d.Person.FullName,
                d.Status == DoctorStatus.Rejected
                && d.VerificationStatus == VerificationStatus.Completed
                && d.RegistrationCorrectionAttempts < Doctor.MaxRegistrationCorrectionAttempts,
                Math.Max(0, Doctor.MaxRegistrationCorrectionAttempts - d.RegistrationCorrectionAttempts)))
            .FirstOrDefaultAsync(ct);
    }
}