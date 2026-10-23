using Medora.Domain.Models;

namespace Medora.Application.UseCases.MedicalRecords;

public record MedicalRecordOutput(
    long Id,
    long AppointmentId,
    string ContentJson,
    bool IsFinalized,
    DateTimeOffset? FinalizedAt,
    DateTime UpdatedAt)
{
    public static MedicalRecordOutput From(MedicalRecord record) =>
        new(record.Id, record.AppointmentId, record.ContentJson, record.IsFinalized, record.FinalizedAt, record.UpdatedAt);
}
