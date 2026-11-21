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
        bool includeNeverQueued,
        CancellationToken ct)
    {
        var pending = VerificationStatus.Pending;

        var pendingStatus   = VerificationStatus.Pending.ToString();

        await unitOfWork.BeginTransactionAsync(ct);

        // Entra no lote quem já passou pela primeira verificação e tem verificação vencida (30 dias) e não está
        // em reagendamento, ou quem está em reagendamento após um inconclusivo e já passou da hora da próxima tentativa.
        // includeNeverQueued (disparo manual) também pega quem está Pending sem nunca ter sido enfileirado.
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
                                     OR ("VerificationStatus" = {pendingStatus} AND (
                                         "LastQueuedVerificationAt" < {staleCutoff}
                                         OR ({includeNeverQueued} AND "LastQueuedVerificationAt" IS NULL)))
                                 )
                             ORDER BY COALESCE("NextVerificationAttemptAt", "VerificationDate") NULLS FIRST
                             LIMIT {batchSize}
                             FOR UPDATE SKIP LOCKED
                             """)
            .ToListAsync(ct);

        // Fecha a transação mesmo sem lote: aberta, ela engoliria o próximo SaveChanges do mesmo DbContext.
        if (ids.Count == 0)
        {
            await unitOfWork.RollbackAsync(ct);
            return [];
        }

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
            .FirstOrDefaultAsync(d => d.Id == doctorId && d.AwaitingFirstVerification, ct);

    public async Task<IReadOnlyList<Guid>> ClaimRegistrationsToEnqueueAsync(
        int batchSize, DateTime now, DateTime staleCutOff, bool includeNeverQueued, CancellationToken ct)
    {
        var pending = VerificationStatus.Pending;
        var pendingStatus = nameof(VerificationStatus.Pending);
        var inconclusiveStatus = nameof(VerificationStatus.Inconclusive);

        await unitOfWork.BeginTransactionAsync(ct);
        
        var ids = await context.Database
            .SqlQuery<Guid>($"""
                             SELECT "Id" AS "Value"
                             FROM "Doctors"
                             WHERE "AwaitingFirstVerification" = TRUE
                                 AND (
                                     ("VerificationStatus" = {inconclusiveStatus} AND "NextVerificationAttemptAt" <= {now})
                                     OR ("VerificationStatus" = {pendingStatus} AND (
                                         "LastQueuedVerificationAt" < {staleCutOff}
                                         OR ({includeNeverQueued} AND "LastQueuedVerificationAt" IS NULL)))
                                 )
                             ORDER BY COALESCE("NextVerificationAttemptAt", "LastQueuedVerificationAt") NULLS FIRST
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
    
    public Task<DoctorVerificationStatusOutput?> GetStatusAsync(Guid userId, CancellationToken ct) =>
        context.Doctors
            .AsNoTracking()
            .Where(d => d.Person.User.Id == userId)
            .Select(d => new DoctorVerificationStatusOutput(d.Status, d.VerificationStatus, d.VerificationDate))
            .FirstOrDefaultAsync(ct);
}