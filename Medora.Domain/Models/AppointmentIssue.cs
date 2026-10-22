using Medora.Domain.Enums;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

/// <summary>
/// A problem reported by the patient about a paid teleconsultation. It holds the doctor's payout until
/// an administrator resolves it, releasing the payout or refunding the patient. Only predefined reasons,
/// no free text. Record kept for audit, so it has no soft delete.
/// </summary>
public class AppointmentIssue : IAuditable
{
    private AppointmentIssue()
    {
    }

    public long Id { get; private set; }

    public long AppointmentId { get; private set; }

    public Appointment Appointment { get; private set; } = null!;

    public Guid PatientId { get; private set; }

    public AppointmentIssueReason Reason { get; private set; }

    public AppointmentIssueStatus Status { get; private set; }

    public AppointmentIssueResolution? Resolution { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public Guid? ResolvedByUserId { get; private set; }

    /// <summary>
    /// Opens a report.
    /// </summary>
    /// <param name="appointmentId">The reported appointment.</param>
    /// <param name="patientId">The patient who reports it.</param>
    /// <param name="reason">The predefined problem.</param>
    public static AppointmentIssue Open(long appointmentId, Guid patientId, AppointmentIssueReason reason)
    {
        if (!Enum.IsDefined(reason))
            throw new ArgumentException("Unknown issue reason.", nameof(reason));

        return new AppointmentIssue
        {
            AppointmentId = appointmentId,
            PatientId = patientId,
            Reason = reason,
            Status = AppointmentIssueStatus.Open
        };
    }

    /// <summary>
    /// Resolves the report.
    /// </summary>
    /// <param name="resolution">Whether the payout was released or the patient refunded.</param>
    /// <param name="adminUserId">The administrator's user identifier.</param>
    public void Resolve(AppointmentIssueResolution resolution, Guid adminUserId)
    {
        if (Status != AppointmentIssueStatus.Open)
            throw new InvalidOperationException("Only an open issue can be resolved.");

        Status = AppointmentIssueStatus.Resolved;
        Resolution = resolution;
        ResolvedAt = DateTimeOffset.UtcNow;
        ResolvedByUserId = adminUserId;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
