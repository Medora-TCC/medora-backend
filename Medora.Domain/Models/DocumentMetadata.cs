using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class DocumentMetadata : IAuditable, ISoftDeletable
{
    public long Id { get; set; }

    public Guid PatientId { get; set; }

    public Patient Patient { get; set; }

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; }

    public DocumentCategory Type { get; set; }

    public required string Key { get; set; }

    public required string OriginalName { get; set; }

    public required string ContentType { get; set; }

    public required long SizeBytes { get; set; }

    public required string BucketName { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
