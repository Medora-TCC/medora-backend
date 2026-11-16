using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.MedicalRecords.GetByPatient;

public class GetMedicalRecordByPatientUseCase(IMedicalRecordQueries recordQueries, CurrentDoctorHelper doctorHelper)
{
    public async Task<IEnumerable<PatientMedicalRecordOutput>> GetMedicalRecordsByPatientId(Guid patientId, Guid userId)
    {
        var doctorId = await doctorHelper.ResolveDoctorId(userId);
        
        if (patientId == Guid.Empty)
            throw new ArgumentException("PatientId inválido.", nameof(patientId));

        if (doctorId == Guid.Empty)
            throw new ArgumentException("DoctorId inválido.", nameof(doctorId));

        var records = await recordQueries.GetMedicalRecordsByPatientId(patientId, doctorId);

        return records;
    }
}