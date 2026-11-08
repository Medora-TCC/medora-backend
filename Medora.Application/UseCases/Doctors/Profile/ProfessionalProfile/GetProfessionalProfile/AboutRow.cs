using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;

public record AboutRow
{
    public string? Bio { get; init; }
    public string[] Languages { get; init; } = [];
}