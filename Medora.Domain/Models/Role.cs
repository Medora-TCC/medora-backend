using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Role : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public string Name { get; private set; } = string.Empty;
  
    public void SetRoleName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("The role name cannot be null or whitespace.");

        Name = name.Trim().ToUpperInvariant();
    }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}
