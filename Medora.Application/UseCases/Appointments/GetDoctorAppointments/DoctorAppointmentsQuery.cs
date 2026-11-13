using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public record DoctorAppointmentsQuery
{
    public long AppointmentId { get; init; }
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = null!;
    public DateTime StartDateTime { get; init; }
    public DateTime EndDateTime { get; init; }
    public AppointmentStatus Status { get; init; }
    public AvailabilityType Type { get; init; }
    public long TotalCount { get; init; }
    public string TimeZoneId { get; init; } = null!;
    public string? MeetingUrl { get; init; }
    public string? Platform { get; init; }
    public string? MeetingCode { get; init; }
    public AddressOutput? Address { get; init; }
}