using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;

public record GetForeigner
{
    public required string BirthCountry { get; init; }

    public DateOnly? NaturalizationDate { get; init; }

    public required string PassportNumber { get; init; }

    public required string PassportIssuerCountry { get; init; }

    public DateOnly PassportIssueDate { get; init; }

    public DateOnly PassportExpirationDate { get; init; }
}
