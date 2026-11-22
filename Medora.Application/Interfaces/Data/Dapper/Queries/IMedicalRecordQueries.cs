using Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;
using Medora.Application.UseCases.MedicalRecords.GetByPatient;
using Medora.Application.UseCases.MedicalRecords.Search;
using Medora.Application.UseCases.Signatures.CollectSignature;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IMedicalRecordQueries
{
    Task<IEnumerable<PatientMedicalRecordOutput>> GetMedicalRecordsByPatientId(Guid patientId, Guid doctorId);

    Task<MedicalRecordSearchPage> SearchByDoctor(MedicalRecordSearchFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Prontuários do médico que pedem ação: rascunho não finalizado, ou finalizado com a assinatura
    /// esperando o médico ("Assinar depois") ou com falha. Mais recentes primeiro.
    /// </summary>
    Task<PendingMedicalRecordsBlock> GetPendingByDoctor(Guid doctorId, int limit);

    /// <summary>Paciente, médico e consulta da receita, para o email da receita assinada.</summary>
    Task<PrescriptionEmailRecipient?> GetPrescriptionEmailRecipient(long prescriptionId);
}