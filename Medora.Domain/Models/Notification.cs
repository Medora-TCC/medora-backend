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

    /// <summary>
    /// Consulta de que o aviso trata, para o app abrir o detalhe ao tocar nele.
    /// </summary>
    public long? AppointmentId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Quando o usuário viu o aviso no app. Separado de <see cref="Status"/>, que conta o envio do push.
    /// </summary>
    public DateTimeOffset? ReadAt { get; private set; }

    /// <summary>
    /// Aviso para o sino do app que também sai como push quando chegar <paramref name="scheduleFor"/>.
    /// O texto vai para a tela de bloqueio do celular: nada de especialidade, diagnóstico ou outro dado de
    /// saúde (LGPD art. 11), só o que o paciente precisa para abrir o app.
    /// </summary>
    public static Notification ForUser(
        Guid userId,
        string title,
        string content,
        CategoryNotification category,
        long? appointmentId,
        DateTimeOffset? scheduleFor = null)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("The userId cannot be empty.");

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("The title cannot be empty.");

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("The content cannot be empty.");

        var now = DateTimeOffset.UtcNow;

        return new Notification
        {
            UserId = userId,
            Title = title.Trim(),
            Content = content.Trim(),
            Type = TypeNotification.Push,
            Category = category,
            Status = StatusNotification.Pending,
            AppointmentId = appointmentId,
            CreatedAt = now,
            ScheduleFor = (scheduleFor ?? now).ToUniversalTime()
        };
    }

    public void MarkAsRead()
    {
        ReadAt ??= DateTimeOffset.UtcNow;
    }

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
