using Medora.Application.Dtos.Documents;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Services.Documents;
using Medora.Domain.Models;
using Microsoft.Extensions.Configuration;

namespace Medora.Application.ApplicationServices;

/// <summary>
/// Monta o PDF clínico (prontuário ou receita) a partir do agregado carregado.
/// Ponto único usado por finalizar, emitir e regenerar o documento.
/// </summary>
public class ClinicalPdfRenderService(IClinicalPdfGenerator generator, IConfiguration configuration)
{
    public byte[] RenderMedicalRecord(MedicalRecord record, DateTimeOffset signedAt)
    {
        var registration = record.Doctor.ProfessionalRegistration.OrderBy(pr => pr.Id).FirstOrDefault()
            ?? throw new ConflictException("O médico não possui registro profissional cadastrado; o documento não pode ser emitido.");

        var rqe = record.Doctor.RqeDoctors.OrderBy(r => r.Id).FirstOrDefault();

        return generator.GenerateMedicalRecord(new MedicalRecordPdfInput(
            PatientName: record.Patient.Person.FullName,
            PatientCpf: record.Patient.Person.CPF ?? string.Empty,
            PatientBirthDate: record.Patient.Person.BirthDate,
            DoctorName: record.Doctor.Person.FullName,
            CouncilNumber: registration.CouncilNumber,
            CouncilState: registration.CouncilState,
            Rqe: rqe?.RqeCode,
            Specialty: rqe?.Specialty.Name,
            AppointmentAt: record.Appointment.StartDateTime,
            AppointmentType: record.Appointment.Type,
            SignedAt: signedAt,
            TimeZoneId: record.Appointment.TimeZoneId,
            ContentJson: record.ContentJson,
            DocumentPublicId: Guid.NewGuid()));
    }

    public byte[] RenderPrescription(Prescription prescription, MedicalRecord record, DateTimeOffset issuedAt)
    {
        var registration = record.Doctor.ProfessionalRegistration.OrderBy(pr => pr.Id).FirstOrDefault()
            ?? throw new ConflictException("O médico não possui registro profissional cadastrado; a receita não pode ser emitida.");

        var rqe = record.Doctor.RqeDoctors.OrderBy(r => r.Id).FirstOrDefault();

        return generator.GeneratePrescription(new PrescriptionPdfInput(
            PatientName: record.Patient.Person.FullName,
            PatientCpf: record.Patient.Person.CPF ?? string.Empty,
            PatientBirthDate: record.Patient.Person.BirthDate,
            DoctorName: record.Doctor.Person.FullName,
            CouncilNumber: registration.CouncilNumber,
            CouncilState: registration.CouncilState,
            Rqe: rqe?.RqeCode,
            Specialty: rqe?.Specialty.Name,
            IssuedAt: issuedAt,
            ExpiresAt: prescription.ExpirationDate,
            TimeZoneId: record.Appointment.TimeZoneId,
            ContentText: prescription.ContentText,
            DocumentPublicId: prescription.PublicId,
            QrTargetUrl: VerificationUrl(prescription)));
    }

    public string VerificationUrl(Prescription prescription)
    {
        var baseUrl = configuration["Signatures:PublicBaseUrl"]
            ?? throw new InvalidOperationException("Signatures:PublicBaseUrl não está configurado.");

        return $"{baseUrl.TrimEnd('/')}/prescriptions/{prescription.PublicId}";
    }
}
