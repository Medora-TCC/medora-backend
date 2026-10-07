using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class RqeDoctor : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public long SpecialtyId { get; set; }

    public Specialty Specialty { get; set; } = null!;

    public string? RqeCode { get; private set; }

    public void SetRqeCode(string rqeCode)
    {
        if (string.IsNullOrWhiteSpace(rqeCode))
            throw new ArgumentException("RqeCode cannot be null or whitespace.");

        RqeCode = rqeCode.Trim();
    }
    public short? Priority { get; private set; }

    public void SetPriority(short priority)
    {
        if (priority is < 1 or > 3)
            throw new ArgumentException(nameof(priority), "Prioridade deve ser entre 1 e 3.");

        Priority = priority;
    }

    public void ClearPriority() => Priority = null;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
