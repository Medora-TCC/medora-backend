using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;

public record ExperienceItem
{
    public long Id { get; init; }
    public string Position { get; init; } = string.Empty;
    public string Organization { get; init; } = string.Empty;
    public string? Location { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public string? Description { get; init; }
}