using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Patient : IAuditable, ISoftDeletable
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public required Guid PersonId {  get; set; }

    public Person Person { get; set; } = null!;

    public string? CnsNumber { get; private set; }

    public void SetCnsNumber(string? cnsNumber)
    {
        
        if (cnsNumber is null)
            throw new ArgumentNullException("The CNS number cannot be null.");

        string treated = cnsNumber.Trim();

        if (treated.Length is not 15)
            throw new ArgumentException("The CNS number must have exactly 15 characters.");

        CnsNumber = treated;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
