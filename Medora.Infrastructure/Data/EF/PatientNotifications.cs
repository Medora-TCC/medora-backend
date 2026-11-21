using Medora.Application.Helpers;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF;

/// <summary>
/// Gera os avisos do paciente (sino do app e push) a partir do que muda ao salvar: consulta confirmada,
/// cancelada, a remarcar ou concluída, e reembolso. Fica num lugar só para nenhum caminho (médico, prazo expirado,
/// bloqueio de agenda, webhook) esquecer de avisar.
/// </summary>
internal static class PatientNotifications
{
    private static readonly TimeSpan ReminderLead = TimeSpan.FromHours(1);

    // lembrete que cairia em menos tempo que isso não vale a pena (a confirmação já avisa)
    private static readonly TimeSpan MinimumReminderLead = TimeSpan.FromMinutes(10);

    public static async Task AddAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var statusChanges = db.ChangeTracker.Entries<Appointment>()
            .Where(e => e.State == EntityState.Modified)
            .Where(e => e.Property(a => a.Status).IsModified
                        && !Equals(e.Property(a => a.Status).OriginalValue, e.Property(a => a.Status).CurrentValue))
            .Select(e => e.Entity)
            .Where(a => a.Status is AppointmentStatus.Confirmed or AppointmentStatus.Canceled or AppointmentStatus.RescheduleNeeded
                        or AppointmentStatus.Completed)
            .ToList();

        var refunds = db.ChangeTracker.Entries<Payment>()
            .Where(e => e.State == EntityState.Modified)
            .Where(e => e.Property(p => p.Status).IsModified
                        && !Equals(e.Property(p => p.Status).OriginalValue, e.Property(p => p.Status).CurrentValue)
                        && e.Entity.Status == PaymentStatus.Refunded)
            .Select(e => e.Entity)
            .ToList();

        if (statusChanges.Count == 0 && refunds.Count == 0)
            return;

        var appointmentIds = statusChanges.Select(a => a.Id).Concat(refunds.Select(p => p.AppointmentId)).Distinct().ToList();

        var contacts = await db.Appointments
            .AsNoTracking()
            .Where(a => appointmentIds.Contains(a.Id))
            .Select(a => new
            {
                a.Id,
                PatientUserId = a.Patient.Person.UserId,
                DoctorName = a.Doctor.Person.SocialName ?? a.Doctor.Person.FullName
            })
            .ToDictionaryAsync(a => a.Id, cancellationToken);

        foreach (var appointment in statusChanges)
        {
            if (!contacts.TryGetValue(appointment.Id, out var contact))
                continue;

            var when = When(appointment);

            switch (appointment.Status)
            {
                case AppointmentStatus.Confirmed:
                    db.Notifications.Add(Notification.ForUser(
                        contact.PatientUserId,
                        "Consulta confirmada",
                        $"{contact.DoctorName} confirmou sua consulta de {when}.",
                        CategoryNotification.AppointmentConfirmed,
                        appointment.Id));

                    AddReminder(db, appointment, contact.PatientUserId, contact.DoctorName);
                    break;

                case AppointmentStatus.Canceled:
                    await DropPendingReminders(db, appointment.Id, cancellationToken);
                    db.Notifications.Add(Notification.ForUser(
                        contact.PatientUserId,
                        "Consulta cancelada",
                        $"Sua consulta com {contact.DoctorName} de {when} foi cancelada.",
                        CategoryNotification.AppointmentCanceled,
                        appointment.Id));
                    break;

                case AppointmentStatus.RescheduleNeeded:
                    await DropPendingReminders(db, appointment.Id, cancellationToken);
                    db.Notifications.Add(Notification.ForUser(
                        contact.PatientUserId,
                        "Consulta precisa ser remarcada",
                        $"O horário de {when} com {contact.DoctorName} não vai acontecer. Escolha um novo horário no app.",
                        CategoryNotification.AppointmentRescheduleNeeded,
                        appointment.Id));
                    break;

                // o paciente fica sabendo que já pode avaliar o médico (o botão aparece no histórico)
                case AppointmentStatus.Completed:
                    db.Notifications.Add(Notification.ForUser(
                        contact.PatientUserId,
                        "Consulta concluída",
                        $"Como foi sua consulta com {contact.DoctorName}? Avalie o atendimento no app.",
                        CategoryNotification.AppointmentCompleted,
                        appointment.Id));
                    break;
            }
        }

        foreach (var payment in refunds)
        {
            if (!contacts.TryGetValue(payment.AppointmentId, out var contact))
                continue;

            db.Notifications.Add(Notification.ForUser(
                contact.PatientUserId,
                "Reembolso feito",
                $"O pagamento da consulta com {contact.DoctorName} foi devolvido no seu cartão.",
                CategoryNotification.PaymentRefunded,
                payment.AppointmentId));
        }
    }

    private static void AddReminder(AppDbContext db, Appointment appointment, Guid patientUserId, string doctorName)
    {
        var remindAt = appointment.StartDateTime - ReminderLead;

        if (remindAt < DateTimeOffset.UtcNow + MinimumReminderLead)
            return;

        var time = TimeZoneInfo.ConvertTime(appointment.StartDateTime, TimeZone(appointment)).ToString("HH:mm");
        var content = appointment.Type == AvailabilityType.Online
            ? $"Teleconsulta com {doctorName} às {time}. A sala abre 5 minutos antes."
            : $"Consulta com {doctorName} às {time}.";

        db.Notifications.Add(Notification.ForUser(
            patientUserId,
            "Sua consulta começa em 1 hora",
            content,
            CategoryNotification.AppointmentRemminder,
            appointment.Id,
            remindAt));
    }

    private static async Task DropPendingReminders(AppDbContext db, long appointmentId, CancellationToken cancellationToken)
    {
        var reminders = await db.Notifications
            .Where(n => n.AppointmentId == appointmentId
                        && n.Category == CategoryNotification.AppointmentRemminder
                        && n.Status == StatusNotification.Pending)
            .ToListAsync(cancellationToken);

        db.Notifications.RemoveRange(reminders);
    }

    private static string When(Appointment appointment) =>
        ScheduleTime.FormatLocal(appointment.StartDateTime, TimeZone(appointment)).Replace(" ", " às ");

    private static TimeZoneInfo TimeZone(Appointment appointment) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(appointment.TimeZoneId, out var timeZone) ? timeZone : TimeZoneInfo.Utc;
}
