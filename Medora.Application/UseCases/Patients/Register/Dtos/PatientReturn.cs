using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Patients.Register.Dtos;

public record PatientReturn
{
    public string? FullName { get; init; }

    public string? Nationality { get; init; }

    public string? Email {  get; init; }

    public string? CnsNumber { get; init; }

    public LegalGuardian? LegalGuardian { get; init; }
}
