using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;
using Medora.Application.UseCases.MedicalRecords.GetByPatient;
using Medora.Application.UseCases.MedicalRecords.Search;
using Medora.Application.UseCases.Signatures.CollectSignature;
using Medora.Domain.Models;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class MedicalRecordQueries(ISqlConnectionFactory connectionFactory) : IMedicalRecordQueries
{
    public async Task<IEnumerable<PatientMedicalRecordOutput>> GetMedicalRecordsByPatientId(Guid patientId, Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $@"
        SELECT
            mr.""{nameof(MedicalRecord.Id)}""          AS ""{nameof(PatientMedicalRecordOutput.Id)}"",
            mr.""{nameof(MedicalRecord.AppointmentId)}"" AS ""{nameof(PatientMedicalRecordOutput.AppointmentId)}"",
            mr.""{nameof(MedicalRecord.ContentJson)}"" AS ""{nameof(PatientMedicalRecordOutput.JsonContent)}"",
            mr.""{nameof(MedicalRecord.CreatedAt)}""   AS ""{nameof(PatientMedicalRecordOutput.DateCreated)}"",
            mr.""{nameof(MedicalRecord.IsFinalized)}"" AS ""{nameof(PatientMedicalRecordOutput.IsFinalized)}"",
            (mr.""{nameof(MedicalRecord.DeletedAt)}"" IS NOT NULL) AS ""{nameof(PatientMedicalRecordOutput.IsDeleted)}""
        FROM ""MedicalRecords"" mr
        WHERE mr.""{nameof(MedicalRecord.PatientId)}"" = @PatientId
        AND mr.""{nameof(MedicalRecord.DoctorId)}"" = @DoctorId
        ORDER BY mr.""{nameof(MedicalRecord.CreatedAt)}"" DESC";

        return await connection.QueryAsync<PatientMedicalRecordOutput>(
            sql, new { PatientId = patientId, DoctorId = doctorId });
    }

    public async Task<MedicalRecordSearchPage> SearchByDoctor(MedicalRecordSearchFilter filter, CancellationToken cancellationToken = default)
    {
        using var connection = connectionFactory.CreateConnection();
        
        const string fromAndWhere = $@"
        FROM ""MedicalRecords"" mr
        JOIN ""Appointments"" a ON a.""{nameof(Appointment.Id)}"" = mr.""{nameof(MedicalRecord.AppointmentId)}""
        JOIN ""Patients"" pt    ON pt.""{nameof(Patient.Id)}"" = mr.""{nameof(MedicalRecord.PatientId)}""
        JOIN ""People"" p       ON p.""{nameof(Person.Id)}"" = pt.""{nameof(Patient.PersonId)}""
        WHERE mr.""{nameof(MedicalRecord.DoctorId)}"" = @DoctorId
          AND mr.""{nameof(MedicalRecord.DeletedAt)}"" IS NULL
          AND (@IsFinalized::boolean IS NULL OR mr.""{nameof(MedicalRecord.IsFinalized)}"" = @IsFinalized::boolean)
          AND (@NamePattern::text IS NULL
               OR unaccent(p.""{nameof(Person.FullName)}"") ILIKE unaccent(@NamePattern::text)
               OR unaccent(COALESCE(p.""{nameof(Person.SocialName)}"", '')) ILIKE unaccent(@NamePattern::text))
          AND (@Cpf::text IS NULL OR p.""{nameof(Person.CPF)}"" LIKE '%' || @Cpf::text || '%')
          AND (@DateFrom::date IS NULL
               OR (a.""{nameof(Appointment.StartDateTime)}"" AT TIME ZONE a.""{nameof(Appointment.TimeZoneId)}"")::date >= @DateFrom::date)
          AND (@DateTo::date IS NULL
               OR (a.""{nameof(Appointment.StartDateTime)}"" AT TIME ZONE a.""{nameof(Appointment.TimeZoneId)}"")::date <= @DateTo::date)";

        const string sql = $@"
        SELECT COUNT(*) {fromAndWhere};

        SELECT
            mr.""{nameof(MedicalRecord.Id)}""            AS ""MedicalRecordId"",
            mr.""{nameof(MedicalRecord.AppointmentId)}"" AS ""AppointmentId"",
            mr.""{nameof(MedicalRecord.ContentJson)}""::text AS ""JsonContent"",
            a.""{nameof(Appointment.StartDateTime)}""    AS ""Date"",
            mr.""{nameof(MedicalRecord.IsFinalized)}""   AS ""IsFinalized"",
            pt.""{nameof(Patient.Id)}""                  AS ""PatientId"",
            p.""{nameof(Person.FullName)}""              AS ""PatientName"",
            to_char(p.""{nameof(Person.BirthDate)}"", 'YYYY-MM-DD') AS ""BirthDate"",
            p.""{nameof(Person.Sex)}""                   AS ""Sex"",
            p.""{nameof(Person.CPF)}""                   AS ""Cpf"",
            (SELECT rx.""{nameof(Prescription.PublicId)}""
             FROM ""Prescriptions"" rx
             WHERE rx.""{nameof(Prescription.MedicalRecordId)}"" = mr.""{nameof(MedicalRecord.Id)}""
               AND rx.""{nameof(Prescription.DeletedAt)}"" IS NULL
             ORDER BY rx.""{nameof(Prescription.CreatedAt)}"" DESC
             LIMIT 1)                                    AS ""PrescriptionPublicId""
        {fromAndWhere}
        ORDER BY a.""{nameof(Appointment.StartDateTime)}"" DESC, mr.""{nameof(MedicalRecord.Id)}"" DESC
        OFFSET @Offset LIMIT @Limit";

        var parameters = new
        {
            filter.DoctorId,
            filter.IsFinalized,
            NamePattern = filter.Name is null ? null : $"%{EscapeLike(filter.Name)}%",
            filter.Cpf,
            DateFrom = filter.DateFrom?.ToDateTime(TimeOnly.MinValue),
            DateTo = filter.DateTo?.ToDateTime(TimeOnly.MinValue),
            filter.Offset,
            filter.Limit
        };

        var command = new CommandDefinition(sql, parameters, cancellationToken: cancellationToken);

        using var multi = await connection.QueryMultipleAsync(command);
        var total = await multi.ReadSingleAsync<long>();
        var rows = await multi.ReadAsync<SearchRow>();

        var items = rows
            .Select(r => new MedicalRecordSearchItemOutput(
                new SearchPatientOutput(r.PatientId, r.PatientName, r.BirthDate, r.Sex, r.Cpf),
                new SearchMedicalRecordSummaryOutput(r.MedicalRecordId, r.AppointmentId, r.JsonContent, r.Date, r.IsFinalized, IsDeleted: false, r.PrescriptionPublicId)))
            .ToList();

        return new MedicalRecordSearchPage(items, (int)total);
    }
    
    public async Task<PendingMedicalRecordsBlock> GetPendingByDoctor(Guid doctorId, int limit)
    {
        using var connection = connectionFactory.CreateConnection();

        // "Pendente" = rascunho (não finalizado) ou finalizado com a assinatura parada no médico
        // (AwaitingDoctor, o "Assinar depois") ou com falha. Consulta sem prontuário não entra.
        const string sql = $@"
        SELECT mr.""{nameof(MedicalRecord.AppointmentId)}"" AS ""{nameof(PendingMedicalRecordItem.AppointmentId)}"",
               mr.""{nameof(MedicalRecord.Id)}""            AS ""{nameof(PendingMedicalRecordItem.MedicalRecordId)}"",
               pe.""{nameof(Person.FullName)}""             AS ""{nameof(PendingMedicalRecordItem.PatientName)}"",
               a.""{nameof(Appointment.StartDateTime)}""    AS ""{nameof(PendingMedicalRecordItem.AppointmentDate)}"",
               CASE
                   WHEN mr.""{nameof(MedicalRecord.IsFinalized)}"" = FALSE THEN 'Draft'
                   WHEN EXISTS (SELECT 1 FROM ""DocumentSignatures"" f
                                WHERE f.""MedicalRecordId"" = mr.""Id"" AND f.""DeletedAt"" IS NULL
                                  AND f.""Status"" = 'Failed') THEN 'SignatureFailed'
                   ELSE 'AwaitingSignature'
               END AS ""{nameof(PendingMedicalRecordItem.Reason)}"",
               COUNT(*) OVER() AS ""{nameof(PendingMedicalRecordItem.TotalCount)}""
        FROM ""MedicalRecords"" mr
        INNER JOIN ""Appointments"" a ON a.""{nameof(Appointment.Id)}"" = mr.""{nameof(MedicalRecord.AppointmentId)}""
        INNER JOIN ""Patients"" pa    ON pa.""{nameof(Patient.Id)}"" = mr.""{nameof(MedicalRecord.PatientId)}""
        INNER JOIN ""People"" pe      ON pe.""{nameof(Person.Id)}"" = pa.""{nameof(Patient.PersonId)}""
        WHERE mr.""{nameof(MedicalRecord.DoctorId)}"" = @DoctorId
          AND mr.""{nameof(MedicalRecord.DeletedAt)}"" IS NULL
          AND a.""{nameof(Appointment.DeletedAt)}"" IS NULL
          AND (mr.""{nameof(MedicalRecord.IsFinalized)}"" = FALSE
               OR EXISTS (SELECT 1 FROM ""DocumentSignatures"" ds
                          WHERE ds.""MedicalRecordId"" = mr.""Id"" AND ds.""DeletedAt"" IS NULL
                            AND ds.""Status"" IN ('AwaitingDoctor', 'Failed')))
        ORDER BY a.""{nameof(Appointment.StartDateTime)}"" DESC
        LIMIT @Limit";

        var rows = (await connection.QueryAsync<PendingMedicalRecordItem>(
            sql, new { DoctorId = doctorId, Limit = limit })).AsList();

        return new PendingMedicalRecordsBlock(rows.FirstOrDefault()?.TotalCount ?? 0, rows);
    }

    public async Task<PrescriptionEmailRecipient?> GetPrescriptionEmailRecipient(long prescriptionId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT rx."PublicId"        AS "PublicId",
                                  rx."SecretCode"      AS "SecretCode",
                                  rx."ExpirationDate"  AS "ExpirationDate",
                                  pu."Email"           AS "PatientEmail",
                                  pp."FullName"        AS "PatientName",
                                  dp."FullName"        AS "DoctorName",
                                  a."StartDateTime"    AS "AppointmentStart",
                                  a."TimeZoneId"       AS "TimeZoneId"
                           FROM "Prescriptions" rx
                           INNER JOIN "MedicalRecords" mr ON mr."Id" = rx."MedicalRecordId"
                           INNER JOIN "Appointments" a    ON a."Id" = mr."AppointmentId"
                           INNER JOIN "Patients" pt       ON pt."Id" = rx."PatientId"
                           INNER JOIN "People" pp         ON pp."Id" = pt."PersonId"
                           INNER JOIN "Users" pu          ON pu."Id" = pp."UserId"
                           INNER JOIN "Doctors" d         ON d."Id" = rx."DoctorId"
                           INNER JOIN "People" dp         ON dp."Id" = d."PersonId"
                           WHERE rx."Id" = @PrescriptionId
                             AND rx."DeletedAt" IS NULL
                           """;

        return await connection.QuerySingleOrDefaultAsync<PrescriptionEmailRecipient>(
            sql, new { PrescriptionId = prescriptionId });
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private sealed class SearchRow
    {
        public long MedicalRecordId { get; set; }
        public long AppointmentId { get; set; }
        public string JsonContent { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public bool IsFinalized { get; set; }
        public Guid PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string BirthDate { get; set; } = string.Empty;
        public string Sex { get; set; } = string.Empty;
        public string? Cpf { get; set; }
        public Guid? PrescriptionPublicId { get; set; }
    }
}