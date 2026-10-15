using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;

public record UpcomingAppointmentItem
{
    public long Id { get; init; }
    public AvailabilityType Type { get; init; }
    public DateTime StartDateTime { get; init; }
    public string PatientName { get; init; } = string.Empty;

    public string MeetingCode {  get; init; } = string.Empty;
    public AppointmentStatus Status { get; init; }
}