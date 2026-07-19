using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Notification
{
    public long Id { get; private set; }

    public Guid UserId { get; private set; }

    public User User { get; set; } = null!;

    public string Title { get; private set; } = string.Empty;

    public string Content { get; private set; } = string.Empty;

    public TypeNotification Type { get; private set; }

    public CategoryNotification Category { get; private set; }

    public StatusNotification Status { get; private set; }

    public DateTimeOffset ScheduleFor { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public string? ErrorMessage { get; private set; }


    public void GenerateNotification(
        Guid userId,
        string title,
        string content,
        TypeNotification type,
        CategoryNotification category,
        StatusNotification status,
        DateTimeOffset scheduleFor)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("The title cannot be empty.");

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("The content cannot be empty.");

        if (scheduleFor < DateTimeOffset.UtcNow)
            throw new ArgumentException("The schedule date cannot be in the past.");

        if (userId == Guid.Empty)
            throw new ArgumentException("The userId cannot be empty.");

        UserId = userId;
        Title = title.Trim();
        Content = content.Trim();
        Type = type;
        Category = category;
        Status = status;
        ScheduleFor = scheduleFor.ToUniversalTime();
    }

    public void MarkAsSent()
    {
        Status = StatusNotification.Sent;
        SentAt = DateTimeOffset.UtcNow;
        ErrorMessage = null;
    }

    public void MarkAsFailed(string error)
    {
        Status = StatusNotification.Failed;
        ErrorMessage = error.Trim();
    }
}
