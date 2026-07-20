using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class AuditLog
{
    public long Id { get; private set; }

    public Guid UserId { get; set; }
    
    public User User { get; set; } = null!;

    public string RecordId { get; set; }

    public string Category { get; private set; } = string.Empty;

    public ActionLog Action { get; private set; }

    public TableName TableName { get; private set; }

    public string? OldValues { get; private set; }

    public string NewValues { get; private set; } = string.Empty;

    public string UserAgent { get; set; } = string.Empty;

    public string IpAddress { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public void GenerateLog(
        Guid userId,
        string recordId,
        string category,
        ActionLog action,
        TableName tableName,
        string? oldValues,
        string newValues,
        string ipAddress,
        string userAgent)
    {
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("The category cannot be empty.");

        if (action == ActionLog.None)
            throw new ArgumentException("The action cannot be none.");

        if (tableName == TableName.None)
            throw new ArgumentException("The table name cannot be none.");

        if (action == ActionLog.Update && string.IsNullOrWhiteSpace(oldValues))
            throw new ArgumentException("Updates must have old values.");

        if (action != ActionLog.Delete && string.IsNullOrWhiteSpace(newValues))
            throw new ArgumentException("Creates and Updates must have new values.");

        UserId = userId;
        RecordId = recordId;
        Category = category.Trim();
        Action = action;
        TableName = tableName;
        OldValues = oldValues?.Trim();
        NewValues = newValues.Trim();
        IpAddress = ipAddress.Trim();
        UserAgent = userAgent.Trim();
        CreatedAt = DateTimeOffset.UtcNow.ToUniversalTime();
    }
}
