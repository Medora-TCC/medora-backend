using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Prescriptions.GetPdf;

public record GetPrescriptionPdfOutput(SignatureStatus SignatureStatus, string? DownloadUrl, DateTime? ExpiresAt);
