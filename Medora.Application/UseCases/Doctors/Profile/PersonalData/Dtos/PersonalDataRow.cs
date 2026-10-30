using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.PersonalData.Dtos;

public record PersonalDataRow
{
    public string FullName { get; init; } = string.Empty;
    public DateOnly BirthDate { get; init; }
    public Sex Sex { get; init; }
    public string? Nationality { get; init; }
    public string? Cpf { get; init; }
    public string Email { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;
    public string? Phone2 { get; init; }
    public string? SocialName { get; init; }
    public string? Gender { get; init; }
    public Race Race { get; init; }
    public string? TimeZoneId { get; init; }

    public bool? IsMotherUnknown { get; init; }
    public string? MothersName { get; init; }
    public string? BirthCity { get; init; }
    public string? BirthState { get; init; }
    public string? Rg { get; init; }
    public string? RgIssuer { get; init; }
    public string? RgIssuerState { get; init; }
    public DateOnly? RgIssueDate { get; init; }


    public string? ForeignerBirthCountry { get; init; }
    public DateOnly? ForeignerNaturalizationDate { get; init; }
    public string? ForeignerPassportNumber { get; init; }
    public string? ForeignerPassportIssuerCountry { get; init; }
    public DateOnly? ForeignerPassportIssueDate { get; init; }
    public DateOnly? ForeignerPassportExpirationDate { get; init; }
}
