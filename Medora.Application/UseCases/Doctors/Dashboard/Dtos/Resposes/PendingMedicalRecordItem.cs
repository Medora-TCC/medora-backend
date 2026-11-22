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

    /// <summary>Por que está pendente: "Draft" (não finalizado), "AwaitingSignature" ou "SignatureFailed".</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>Usado só pelo Dapper (COUNT(*) OVER()); não vai na resposta.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public long TotalCount { get; init; }
}
