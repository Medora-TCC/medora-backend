using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Person : ISoftDeletable, IAuditable
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public User User { get; set; } = null!;

    public Guid UserId { get; set; }

    public Foreigner? Foreigner { get; private set; }

    public Doctor? Doctor { get; set; }

    public Patient? Patient { get; set; }

    public required string FullName { get; set; }

    public string? SocialName { get; set; }

    public required DateOnly BirthDate { get; set; }

    public string? CPF { get; private set; }

    public string? Nationality { get; private set; }

    public void SetIdentity(string? cpf, string? nationality, Foreigner? foreigner)
    {
        if (string.IsNullOrWhiteSpace(nationality))
            throw new ArgumentException("A nacionalidade é obrigatória.");

        Nationality = nationality.Trim().ToUpper();

        if (Nationality is "BR")
        {
            if (string.IsNullOrWhiteSpace(cpf))
                throw new ArgumentException("CPF é obrigatório para cidadãos brasileiros.");
        }
        else
        {
            if (foreigner is null)
                throw new ArgumentException("Informações de estrangeiro são necessárias para cidadãos não brasileiros.");
        }

        CPF = string.IsNullOrWhiteSpace(cpf) ? null : cpf.Trim();
        Foreigner = foreigner;
    }

    public string? RG { get; private set; }

    public string? RGIssuer { get; private set; }

    public string? RGIssuerState { get; private set; }

    public DateOnly? RGIssueDate { get; private set; }

    public void SetRg(string rg, string rgIssuer, string rgIssuerState, DateOnly rgIssueDate)
    {
        RG = rg;
        RGIssuer = rgIssuer.ToUpper().Trim();
        RGIssuerState = rgIssuerState.ToUpper().Trim();
        RGIssueDate = rgIssueDate;
    }

    public void ClearRg()
    {
        RG = string.Empty;
        RGIssuer = string.Empty;
        RGIssuerState = string.Empty;
        RGIssueDate = null;
    }

    public string? BirthCity { get; private set; }

    public string? BirthState { get; private set; }

    public void SetBirthPlace(string birthCity, string birthState, string nationality)
    {
        if (string.IsNullOrEmpty(birthCity))
            throw new ArgumentException("A cidade de nascimento é obrigatória.");

        BirthCity = birthCity.Trim();

        if (nationality is "BR")
        {
            if (string.IsNullOrWhiteSpace(birthState))
                throw new ArgumentException("O estado de nascimento é obrigatório para cidadãos brasileiros.");

            BirthState = birthState.Trim().ToUpper();
        }
        else
        {
            BirthState = string.IsNullOrWhiteSpace(birthState) ? null : birthState.Trim().ToUpper();
        }
    }

    public void UpdateContact(string phone, string? phone2, string? socialName, string? gender, Race race, string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("O telefone é obrigatório.");

        if (!string.IsNullOrWhiteSpace(timeZoneId) && !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            throw new ArgumentException("Fuso horário desconhecido.");

        Phone = OnlyDigits(phone);
        Phone2 = string.IsNullOrWhiteSpace(phone2) ? null : OnlyDigits(phone2);
        SocialName = string.IsNullOrWhiteSpace(socialName) ? null : socialName.Trim();
        Gender = string.IsNullOrWhiteSpace(gender) ? null : gender.Trim();
        Race = race;

        TimeZoneId = string.IsNullOrWhiteSpace(timeZoneId)
            ? DoctorSchedule.DefaultTimeZoneId
            : timeZoneId;
    }

    public void UpdateComplementary(
    bool isMotherUnknown, string? mothersName,
    string? birthCity, string? birthState,
    string? rg, string? rgIssuer, string? rgIssuerState, DateOnly? rgIssueDate,
    DateOnly today)
    {
        IsMotherUnknown = isMotherUnknown;
        MothersName = isMotherUnknown ? null : NullIfEmpty(mothersName);

        var city = NullIfEmpty(birthCity);
        var state = NullIfEmpty(birthState)?.ToUpper();

        if (city is null && state is not null)
            throw new ArgumentException("Informe a cidade de nascimento junto com o estado.");

        if (city is not null && Nationality == "BR" && state is null)
            throw new ArgumentException("O estado de nascimento é obrigatório para brasileiros.");

        BirthCity = city;
        BirthState = state;

        var rgNumber = NullIfEmpty(rg);
        var issuer = NullIfEmpty(rgIssuer)?.ToUpper();
        var issuerState = NullIfEmpty(rgIssuerState)?.ToUpper();

        if (rgNumber is null && issuer is null && issuerState is null && rgIssueDate is null)
        {
            RG = null;
            RGIssuer = null;
            RGIssuerState = null;
            RGIssueDate = null;
            return;
        }

        if (rgNumber is null || issuer is null || issuerState is null || rgIssueDate is null)
            throw new ArgumentException("Preencha todos os dados do RG ou deixe todos vazios.");

        if (rgIssueDate > today)
            throw new ArgumentException("A data de emissão do RG não pode ser no futuro.");

        RG = rgNumber;
        RGIssuer = issuer;
        RGIssuerState = issuerState;
        RGIssueDate = rgIssueDate;
    }
    private static string? NullIfEmpty(string? value) =>
    string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string OnlyDigits(string value) => new(value.Where(char.IsDigit).ToArray());

    public required Sex Sex { get; set; }

    public string? Gender { get; set; }

    public required Race Race { get; set; } = Race.None;

    public bool? IsMotherUnknown { get; set; }

    public string? MothersName { get; set; }

    public required string Phone { get; set; }

    public string? Phone2 { get; set; }

    public string TimeZoneId { get; private set; } = DoctorSchedule.DefaultTimeZoneId;

    public void SetTimeZone(string timeZoneId)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            throw new ArgumentException("Fuso horário desconhecido.", nameof(timeZoneId));
        TimeZoneId = timeZoneId;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
