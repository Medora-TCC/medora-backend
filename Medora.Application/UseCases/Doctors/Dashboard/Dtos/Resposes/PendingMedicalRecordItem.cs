using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;

public record PendingMedicalRecordItem
{
    public long AppointmentId { get; init; }
    public long? MedicalRecordId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public DateTime AppointmentDate { get; init; }
}
