using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.PersonalData.Dtos;

public record ForeignerData(
    string BirthCountry,
    DateOnly? NaturalizationDate,
    string? PassportNumber,
    string? PassportIssuerCountry,
    DateOnly PassportIssueDate,
    DateOnly PassportExpirationDate);
