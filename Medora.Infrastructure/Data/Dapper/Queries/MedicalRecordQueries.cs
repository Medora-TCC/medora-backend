using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.MedicalRecords.GetByPatient;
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
}