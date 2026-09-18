namespace Medora.Domain.Enums;

public enum AppointmentStatus
{
    Available,
    Scheduled,
    AwaitingPayment,
    AwaitingConfirmation,
    Confirmed,
    InProgress,
    Completed,
    RescheduleNeeded,
    Canceled,
    Absent
}
