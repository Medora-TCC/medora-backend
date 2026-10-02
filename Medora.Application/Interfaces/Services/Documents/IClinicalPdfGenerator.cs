using Medora.Application.Dtos.Documents;

namespace Medora.Application.Interfaces.Services.Documents;

public interface IClinicalPdfGenerator
{
    byte[] GenerateMedicalRecord(MedicalRecordPdfInput input);

    byte[] GeneratePrescription(PrescriptionPdfInput input);
}
