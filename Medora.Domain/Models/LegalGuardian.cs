using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class LegalGuardian : IAuditable, ISoftDeletable
{

    public long Id { get; private set; }

    public Guid PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    public string FullName { get; private set; } = string.Empty;

    public string CPF { get; private set; } = string.Empty;

    public RelationShipType RelationShipType { get; private set; }

    public void SetGuardian(string fullName, string cpf, RelationShipType relationshipType)
    { 
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("The full name cannot be null or empty.");

        if (string.IsNullOrWhiteSpace(cpf))
            throw new ArgumentException("The CPF cannot be null or empty.");

        string treated = cpf.Trim();

        if (treated.Length is not 11)
            throw new ArgumentException("The CPF must have exactly 11 characters.");

        FullName = fullName.Trim();
        CPF = treated;
        RelationShipType = relationshipType;
    }
    public void Deactivate()
    {
        InactiveAt = DateTimeOffset.UtcNow.ToUniversalTime();
    }
    public DateTimeOffset? InactiveAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
