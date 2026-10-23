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
