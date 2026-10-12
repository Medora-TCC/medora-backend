using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;

public record ActiveTeleconsultationItem
{
    public long AppointmentId { get; init; }
    public string MeetingCode { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;
    public DateTime StartDateTime { get; init; }
}