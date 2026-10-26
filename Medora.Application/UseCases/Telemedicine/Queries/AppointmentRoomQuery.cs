using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Telemedicine.Queries;

public record AppointmentRoomQuery
{
    public long AppointmentId { get; init; }
    public Guid PatientId { get; init; }
    public Guid DoctorId { get; init; }
    public DateTimeOffset StartDateTime { get; init; }
    public DateTimeOffset EndDateTime { get; init; }
    public AppointmentStatus Status { get; init; }
    public AvailabilityType Type { get; init; }
    
    public AppointmentRoomQuery() { }
}