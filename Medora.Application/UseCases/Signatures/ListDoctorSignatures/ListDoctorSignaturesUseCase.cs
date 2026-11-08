using FluentValidation;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Signatures.ListDoctorSignatures;

public class ListDoctorSignaturesUseCase(
    IValidator<ListDoctorSignaturesInput> validator,
    IDocumentSignatureQueries signatureQueries,
    CurrentDoctorHelper currentDoctorHelper
)
{
    public async Task<ListDoctorSignaturesOutput> Execute(
        ListDoctorSignaturesInput input,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);

        var doctorId = await currentDoctorHelper.ResolveDoctorId(input.UserId);

        var rows = await signatureQueries.ListDoctorSignatures(
            doctorId, input.Status, input.Page, input.PageSize, cancellationToken);

        var items = rows.Select(ToOutput).ToList();

        return new ListDoctorSignaturesOutput(items, input.Page, input.PageSize,
            rows.Count == 0 ? 0 : rows[0].TotalCount);
    }

    private static DoctorSignatureOutput ToOutput(DoctorSignatureQuery row) => new(
        row.SignatureId,
        row.PrescriptionPublicId is null ? DocumentCategory.MedicalRecord : DocumentCategory.Prescription,
        row.Status,
        row.HasEnvelope,
        row.MedicalRecordId,
        row.PrescriptionPublicId,
        row.AppointmentId,
        row.PatientName,
        row.AttemptCount,
        ToUtc(row.FrozenAt),
        ToUtc(row.QueuedAt));

    // Dapper devolve timestamptz como DateTime; trata como UTC.
    private static DateTimeOffset? ToUtc(DateTime? value) =>
        value is null ? null : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));
}
