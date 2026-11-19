using Medora.Application.Interfaces.Services.Audit;
using Medora.Domain.Constants;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace Medora.Infrastructure.Audit;

public class AuditTrailInterceptor(IHttpContextAccessor httpContextAccessor) : SaveChangesInterceptor
{
    private readonly List<PendingChange> _pending = [];
    private IDbContextTransaction? _ownedTransaction;
    private bool _savingAudit;

    private sealed record FieldChange(string Field, object? Old, object? New);

    private sealed record PendingChange(EntityEntry Entry, string Operation, List<FieldChange> Changes);

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (_savingAudit || eventData.Context is not { } context)
            return await base.SavingChangesAsync(eventData, result, cancellationToken);

        Capture(context);

        if (_pending.Count > 0 && context.Database.CurrentTransaction is null)
            _ownedTransaction = await context.Database.BeginTransactionAsync(cancellationToken);

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (_savingAudit || _pending.Count == 0 || eventData.Context is not { } context)
            return await base.SavedChangesAsync(eventData, result, cancellationToken);

        try
        {
            _savingAudit = true;

            context.Set<AuditEntry>().AddRange(_pending.Select(ToAuditEntry));
            await context.SaveChangesAsync(cancellationToken);

            if (_ownedTransaction is not null)
                await _ownedTransaction.CommitAsync(cancellationToken);
        }
        finally
        {
            _savingAudit = false;
            _pending.Clear();
            await DisposeOwnedTransactionAsync();
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override async Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        if (!_savingAudit)
        {
            _pending.Clear();
            await DisposeOwnedTransactionAsync();
        }

        await base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private async Task DisposeOwnedTransactionAsync()
    {
        if (_ownedTransaction is null) return;

        await _ownedTransaction.DisposeAsync();
        _ownedTransaction = null;
    }

    private void Capture(DbContext context)
    {
        _pending.Clear();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;

            if (!AuditTrailPolicy.AuditedEntities.Contains(entry.Metadata.ClrType.Name))
                continue;

            var changes = new List<FieldChange>();

            foreach (var property in entry.Properties)
            {
                var field = property.Metadata.Name;
                if (AuditTrailPolicy.IsIgnored(field))
                    continue;

                if (entry.State == EntityState.Modified &&
                    (!property.IsModified || Equals(property.OriginalValue, property.CurrentValue)))
                    continue;

                var old = entry.State == EntityState.Added ? null : property.OriginalValue;
                var current = entry.State == EntityState.Deleted ? null : property.CurrentValue;

                changes.Add(AuditTrailPolicy.CanRecordValue(field)
                    ? new FieldChange(field, old, current)
                    : new FieldChange(field, null, null));
            }

            if (changes.Count > 0)
                _pending.Add(new PendingChange(entry, OperationName(entry, changes), changes));
        }
    }

    private static string OperationName(EntityEntry entry, List<FieldChange> changes)
    {
        if (entry.State == EntityState.Modified && changes.Any(c => c.Field == "DeletedAt" && c.New is not null))
            return "SoftDeleted";

        return entry.State.ToString();
    }

    private AuditEntry ToAuditEntry(PendingChange change)
    {
        var user = httpContextAccessor.HttpContext?.User;

        var resourceId = string.Join(",", change.Entry.Properties
            .Where(p => p.Metadata.IsPrimaryKey())
            .Select(p => p.CurrentValue?.ToString()));

        var metadata = new
        {
            operation = change.Operation,
            changes = change.Changes.Select(c => AuditTrailPolicy.CanRecordValue(c.Field)
                ? (object)new { field = c.Field, old = c.Old, @new = c.New }
                : new { field = c.Field }),
        };

        return new AuditEntry
        {
            OccurredAtUtc = DateTime.UtcNow,
            TraceId = Activity.Current?.TraceId.ToString() ?? httpContextAccessor.HttpContext?.TraceIdentifier,
            UserId = Guid.TryParse(user?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null,
            Role = user?.FindFirstValue(ClaimTypes.Role),
            Process = AuditProcesses.DataChange,
            ResourceType = change.Entry.Metadata.ClrType.Name,
            ResourceId = resourceId,
            Result = AuditResult.Success,
            MetadataJson = JsonSerializer.Serialize(metadata),
        };
    }
}
