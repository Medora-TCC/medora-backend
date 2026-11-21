using Medora.Application.UseCases.MedicalRecords.GetByPatient;
using Medora.Application.UseCases.MedicalRecords.Search;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IMedicalRecordQueries
{
    Task<IEnumerable<PatientMedicalRecordOutput>> GetMedicalRecordsByPatientId(Guid patientId, Guid doctorId);

    Task<MedicalRecordSearchPage> SearchByDoctor(MedicalRecordSearchFilter filter,
        CancellationToken cancellationToken = default);
}