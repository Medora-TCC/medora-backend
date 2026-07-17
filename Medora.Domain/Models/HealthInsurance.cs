using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class HealthInsurance : IAuditable, ISoftDeletable
{
    public long Id { get; set; }

    public string Name { get; private set; } = string.Empty;

    public string AnsCode { get; private set; } = string.Empty;

    public string PlanCode { get; private set; } = string.Empty;

    public void SetHealthInsuranceCodes(string ansCode, string planCode, string name)
    {
        if (string.IsNullOrWhiteSpace(ansCode))
        {
            throw new ArgumentException("ANS code cannot be null or empty.", nameof(ansCode));
        }
        if (string.IsNullOrWhiteSpace(planCode))
        {
            throw new ArgumentException("Plan code cannot be null or empty.", nameof(planCode));
        }
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name cannot be null or empty.", nameof(name));
        }

        Name = name.Trim();
        AnsCode = ansCode.Trim();
        PlanCode = planCode.Trim();
    }

    public string? Abbreviation { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
