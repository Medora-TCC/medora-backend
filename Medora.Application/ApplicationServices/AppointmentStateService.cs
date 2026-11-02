using Medora.Application.Interfaces.Services;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.ApplicationServices;

public sealed class AppointmentStateService : IAppointmentStateService
{
    /// <summary>
    /// Moves an online appointment from Scheduled to AwaitingPayment.
    /// </summary>
    public void MoveToAwaitingPayment(Appointment appointment)
    {
        EnsureAppointment(appointment);
        EnsureType(appointment, AvailabilityType.Online, "Only online appointments can await payment.");
        EnsureStatus(appointment, AppointmentStatus.Scheduled, "Only scheduled appointments can await payment.");
        appointment.ChangeStatus(AppointmentStatus.AwaitingPayment);
    }

    /// <summary>
    /// Moves an appointment to AwaitingConfirmation after payment authorization or creation.
    /// </summary>
    public void MoveToAwaitingConfirmation(Appointment appointment)
    {
        EnsureAppointment(appointment);

        if (appointment.Status is not AppointmentStatus.AwaitingPayment
            && !(appointment.Status == AppointmentStatus.Scheduled && appointment.Type == AvailabilityType.InPerson))
        {
            throw new InvalidOperationException(
                "Only an online appointment awaiting payment or a scheduled in-person appointment can await confirmation.");
        }

        appointment.ChangeStatus(AppointmentStatus.AwaitingConfirmation);
    }

    /// <summary>
    /// Confirms an appointment awaiting confirmation.
    /// </summary>
    public void Confirm(Appointment appointment)
    {
        EnsureAppointment(appointment);
        EnsureStatus(appointment, AppointmentStatus.AwaitingConfirmation, "Only appointments awaiting confirmation can be confirmed.");
        appointment.ChangeStatus(AppointmentStatus.Confirmed);
    }

    /// <summary>
    /// Starts a confirmed appointment.
    /// </summary>
    public void StartAppointment(Appointment appointment)
    {
        EnsureAppointment(appointment);
        EnsureStatus(appointment, AppointmentStatus.Confirmed, "Only confirmed appointments can be started.");
        appointment.ChangeStatus(AppointmentStatus.InProgress);
    }

    /// <summary>
    /// Completes an appointment in progress.
    /// </summary>
    public void Complete(Appointment appointment)
    {
        EnsureAppointment(appointment);
        EnsureStatus(appointment, AppointmentStatus.InProgress, "Only appointments in progress can be completed.");
        appointment.ChangeStatus(AppointmentStatus.Completed);
    }

    /// <summary>
    /// Marks an appointment as requiring rescheduling.
    /// </summary>
    public void MarkAsRescheduleNeeded(Appointment appointment)
    {
        EnsureAppointment(appointment);

        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Canceled)
        {
            throw new InvalidOperationException(
                "Completed or cancelled appointments cannot be marked as requiring rescheduling.");
        }

        appointment.ChangeStatus(AppointmentStatus.RescheduleNeeded);
    }

    /// <summary>
    /// Rejects an appointment awaiting confirmation.
    /// </summary>
    public void Reject(Appointment appointment)
    {
        EnsureAppointment(appointment);
        EnsureStatus(appointment, AppointmentStatus.AwaitingConfirmation, "Only appointments awaiting confirmation can be rejected.");
        appointment.Cancel(CancellationReason.RejectedByDoctor);
    }

    private static void EnsureAppointment(Appointment appointment)
    {
        ArgumentNullException.ThrowIfNull(appointment);
    }

    private static void EnsureType(Appointment appointment, AvailabilityType expected, string message)
    {
        if (appointment.Type != expected)
            throw new InvalidOperationException(message);
    }

    private static void EnsureStatus(Appointment appointment, AppointmentStatus expected, string message)
    {
        if (appointment.Status != expected)
            throw new InvalidOperationException(message);
    }
}