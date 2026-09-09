using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Patients.Register.Dtos;

public record RegisterPatient
{
    public required string Email { get; init; }

    public required string Password { get; init; }

    public required string FullName { get; init;  }

    public required Sex Sex {  get; init; }

    public required Race Race { get; init; }

    public required string Nationality { get; init; }

    public required string Phone {  get; init; }

    public required DateTime BirthDate { get; init; }

    public string? CnsNumber { get; init; }

    public string? Cpf {  get; init; }

    public GetForeigner? Foreigner { get; init; }

    public LegalGuardian? LegalGuardian { get; init; }

}
