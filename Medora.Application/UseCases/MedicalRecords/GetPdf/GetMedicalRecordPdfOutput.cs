using Medora.Domain.Enums;

namespace Medora.Application.UseCases.MedicalRecords.GetPdf;

public record GetMedicalRecordPdfOutput(SignatureStatus SignatureStatus, string? DownloadUrl, DateTime? ExpiresAt);
