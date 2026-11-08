using Medora.Application.UseCases.MedicalRecords.GetByPatient;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IMedicalRecordQueries
{
    Task<IEnumerable<PatientMedicalRecordOutput>> GetMedicalRecordsByPatientId(Guid patientId, Guid doctorId);
}