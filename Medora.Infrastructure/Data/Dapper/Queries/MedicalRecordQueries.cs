using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.MedicalRecords.GetByPatient;
using Medora.Application.UseCases.MedicalRecords.Search;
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
            p.""{nameof(Person.CPF)}""                   AS ""Cpf""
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
                new SearchMedicalRecordSummaryOutput(r.MedicalRecordId, r.AppointmentId, r.JsonContent, r.Date, r.IsFinalized, IsDeleted: false)))
            .ToList();

        return new MedicalRecordSearchPage(items, (int)total);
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
    }
}