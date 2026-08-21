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

    public string Key { get; set; }

    public string OriginalName { get; set; }

    public string ContentType { get; set; }

    public long SizeBytes { get; set; }

    public string BucketName { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
