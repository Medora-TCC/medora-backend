using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class HealthInsurance : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string AnsCode { get; private set; } = string.Empty;

    public string PlanCode { get; private set; } = string.Empty;

    public string? Abbreviation { get; private set; }

    public void SetHealthInsuranceCodes(string ansCode, string planCode, string name, string? abbreviation = null)
    {
        if (string.IsNullOrWhiteSpace(ansCode))
            throw new ArgumentException("ANS code cannot be null or empty.");

        if (string.IsNullOrWhiteSpace(planCode))
            throw new ArgumentException("Plan code cannot be null or empty.");

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be null or empty.");

        Name = name.Trim();
        AnsCode = ansCode.Trim();
        PlanCode = planCode.Trim();
        Abbreviation = abbreviation?.Trim();
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

}
