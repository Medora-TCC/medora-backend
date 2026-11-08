using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Signatures.ListDoctorSignatures;
using Medora.Domain.Enums;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class DocumentSignatureQueries(ISqlConnectionFactory connectionFactory) : IDocumentSignatureQueries
{
    public async Task<List<DoctorSignatureQuery>> ListDoctorSignatures(
        Guid doctorId,
        SignatureStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        const string sql = """
                           SELECT ds."Id" AS "SignatureId",
                                  ds."Status",
                                  (ds."ExternalEnvelopeId" IS NOT NULL) AS "HasEnvelope",
                                  mr."Id" AS "MedicalRecordId",
                                  p."PublicId" AS "PrescriptionPublicId",
                                  mr."AppointmentId",
                                  pe."FullName" AS "PatientName",
                                  ds."AttemptCount",
                                  ds."FrozenAt",
                                  ds."QueuedAt",
                                  COUNT(*) OVER() AS "TotalCount"
                           FROM "DocumentSignatures" ds
                           LEFT JOIN "Prescriptions" p ON p."Id" = ds."PrescriptionId"
                           INNER JOIN "MedicalRecords" mr ON mr."Id" = COALESCE(ds."MedicalRecordId", p."MedicalRecordId")
                           INNER JOIN "Appointments" a ON a."Id" = mr."AppointmentId"
                           INNER JOIN "Patients" pa ON pa."Id" = a."PatientId"
                           INNER JOIN "People" pe ON pe."Id" = pa."PersonId"
                           WHERE mr."DoctorId" = @DoctorId
                             AND ds."DeletedAt" IS NULL
                             AND (@Status::text IS NULL AND ds."Status" IN ('AwaitingDoctor', 'Failed', 'Pending', 'Submitted')
                                  OR ds."Status" = @Status::text)
                           ORDER BY CASE WHEN ds."Status" IN ('AwaitingDoctor', 'Failed') THEN 0 ELSE 1 END,
                                    ds."FrozenAt" DESC,
                                    ds."Id" DESC
                           LIMIT @PageSize OFFSET @Offset
                           """;

        using var connection = connectionFactory.CreateConnection();

        var result = await connection.QueryAsync<DoctorSignatureQuery>(
            new CommandDefinition(sql, new
            {
                DoctorId = doctorId,
                Status = status?.ToString(),
                PageSize = pageSize,
                Offset = (page - 1) * pageSize
            }, cancellationToken: ct));

        return result.AsList();
    }
}
