using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.PersonalData.Dtos;

public record PersonalDataResponse(
    // Identidade
    string FullName,
    DateOnly BirthDate,
    Sex Sex,
    string? Nationality,
    string? Cpf,
    string Email,
    // Contato
    string Phone,
    string? Phone2,
    string? SocialName,
    string? Gender,
    Race Race,
    string? TimeZoneId,
    // Complementares
    bool? IsMotherUnknown,
    string? MothersName,
    string? BirthCity,
    string? BirthState,
    string? Rg,
    string? RgIssuer,
    string? RgIssuerState,
    DateOnly? RgIssueDate,
    // Só estrangeiro
    ForeignerData? Foreigner);

