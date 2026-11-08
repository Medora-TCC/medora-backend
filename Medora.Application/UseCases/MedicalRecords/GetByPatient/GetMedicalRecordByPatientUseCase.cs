using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.MedicalRecords.GetByPatient;

public class GetMedicalRecordByPatientUseCase(IMedicalRecordQueries recordQueries)
{
    public async Task<IEnumerable<PatientMedicalRecordOutput>> GetMedicalRecordsByPatientId(Guid patientId, Guid doctorId)
    {
        if (patientId == Guid.Empty)
            throw new ArgumentException("PatientId inválido.", nameof(patientId));

        if (doctorId == Guid.Empty)
            throw new ArgumentException("DoctorId inválido.", nameof(doctorId));

        var records = await recordQueries.GetMedicalRecordsByPatientId(patientId, doctorId);

        return records;
    }
}