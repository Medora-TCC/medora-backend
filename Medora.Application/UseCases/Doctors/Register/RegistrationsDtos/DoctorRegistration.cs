using Medora.Domain.Enums;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;

public record DoctorRegistration
{
    public required string Email { get; init; }
    public required string Password { get; init; }
    public required string FullName { get; init; }
    public required string Nationality { get; init; }

    public required DateOnly BirthDate { get; init; }
    public required Sex Sex { get; init; }
    public required Race Race { get; init; }
    public required string Phone { get; init; }

    [JsonPropertyName("cpf")]
    public string? Cpf { get; init; }

    public string? Gender { get; init; }
    public bool? IsMotherUnknown { get; init; }
    public string? MothersName { get; init; }

    public required string Crm { get; init; }
    public required string CrmState { get; init; }

    public GetForeigner? Foreigner { get; init; }

    public DoctorAddressRegistration? Address { get; init; }
}
