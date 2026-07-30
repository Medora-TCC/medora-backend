using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Prescription : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public long MedicalRecordId { get; set; }

    public MedicalRecord MedicalRecord { get; set; } = null!;

    public Guid PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public string ContentText { get; private set; } = string.Empty;

    public string PdfFilePath { get; private set; } = string.Empty;

    public string DocumentHash { get; private set; } = string.Empty;

    public SignatureType SignatureType { get; private set; } = SignatureType.None;

    public DateTimeOffset SignedAt { get; private set; }

    public bool IsDispensed { get; private set; }

    public DateTimeOffset ExpirationDate { get; private set; }

    public void SetPrescriptionDetails(
        string contentText,
        string pdfFilePath,
        string documentHash,
        SignatureType signatureType,
        DateTimeOffset expirationDate)
    {

        if (string.IsNullOrWhiteSpace(contentText))
            throw new ArgumentException("The content of the prescription cannot be empty.");

        if (string.IsNullOrWhiteSpace(pdfFilePath))
            throw new ArgumentException("The PDF file path cannot be empty.");

        if (string.IsNullOrWhiteSpace(documentHash))
            throw new ArgumentException("The document hash cannot be empty.");

        if (signatureType == SignatureType.None)
            throw new ArgumentException("The signature type cannot be none.");

        ContentText = contentText.Trim();
        PdfFilePath = pdfFilePath.Trim();
        DocumentHash = documentHash.Trim();
        SignatureType = signatureType;
        SignedAt = DateTimeOffset.UtcNow.ToUniversalTime();
        ExpirationDate = expirationDate.ToUniversalTime();
    }

    public void MarkAsDispensed()
    {
        IsDispensed = true;
    }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
