using Medora.Domain.Enums;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

public class Appointment : IAuditable, ISoftDeletable
{
    // esses status permitem mudanças
    private static readonly AppointmentStatus[] Open = [AppointmentStatus.Scheduled, AppointmentStatus.Confirmed];

    // uma consulta paga ainda não confirmada também pode ser cancelada
    private static readonly AppointmentStatus[] Cancelable =
        [AppointmentStatus.Scheduled, AppointmentStatus.Confirmed, AppointmentStatus.AwaitingPayment, AppointmentStatus.AwaitingConfirmation];

    private Appointment()
    {
    }

    public long Id { get; private set; }

    public Guid PatientId { get; private set; }

    public Patient Patient { get; private set; } = null!;

    public Guid DoctorId { get; private set; }

    public Doctor Doctor { get; private set; } = null!;

    public DateTimeOffset StartDateTime { get; private set; }

    public DateTimeOffset EndDateTime { get; private set; }

    public AppointmentStatus Status { get; private set; }

    public AvailabilityType Type { get; private set; }

    public string TimeZoneId { get; private set; } = null!;

    /// <summary>
    /// Gets the price frozen at scheduling time. Zero for appointments that do not require payment.
    /// </summary>
    public decimal Price { get; private set; }

    /// <summary>
    /// Freezes the appointment price.
    /// </summary>
    /// <param name="price">The price, which cannot be negative.</param>
    public void SetPrice(decimal price)
    {
        if (price < 0)
            throw new ArgumentException("Price cannot be negative.", nameof(price));

        Price = price;
    }

    public static Appointment Schedule(
        Guid patientId,
        Guid doctorId,
        DateTimeOffset startDateTime,
        DateTimeOffset endDateTime,
        AvailabilityType type,
        string timeZoneId)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            throw new ArgumentException("Fuso horário desconhecido.", nameof(timeZoneId));

        if (type is AvailabilityType.Any)
            throw new ArgumentException("A consulta precisa ser presencial ou online.", nameof(type));

        if (startDateTime.ToUniversalTime() < DateTimeOffset.UtcNow)
            throw new ArgumentException("Start date and time cannot be earlier than the current date and time.", nameof(startDateTime));

        if (startDateTime >= endDateTime)
            throw new ArgumentException("Start date and time must be earlier than end date and time.", nameof(endDateTime));

        return new Appointment
        {
            PatientId = patientId,
            DoctorId = doctorId,
            StartDateTime = startDateTime.ToUniversalTime(),
            EndDateTime = endDateTime.ToUniversalTime(),
            Status = AppointmentStatus.Scheduled,
            Type = type,
            TimeZoneId = timeZoneId
        };
    }

    public void Confirm() => Transition(AppointmentStatus.Confirmed, [AppointmentStatus.Scheduled], "confirmada");

    public void Complete() => Transition(AppointmentStatus.Completed, Open, "concluída");

    public void MarkAbsent() => Transition(AppointmentStatus.Absent, Open, "marcada como ausência");

    /// <summary>
    /// Gets why the appointment was cancelled. Null while it is not cancelled.
    /// </summary>
    public CancellationReason? CancellationReason { get; private set; }

    public void Cancel(CancellationReason? reason = null)
    {
        Transition(AppointmentStatus.Canceled, Cancelable, "cancelada");
        CancellationReason ??= reason;
    }

    private void Transition(AppointmentStatus target, IReadOnlyList<AppointmentStatus> allowedFrom, string action)
    {
        if (Status == target)
            return;

        if (!allowedFrom.Contains(Status))
            throw new InvalidOperationException($"Uma consulta com status '{Status}' não pode ser {action}.");

        Status = target;
    }

    public void ChangeStatus(AppointmentStatus status)
    {
        Status = status;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
