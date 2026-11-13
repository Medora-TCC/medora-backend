using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;

public record EducationItem
{
    public long Id { get; init; }
    public EducationType Type { get; init; }
    public string Institution { get; init; } = string.Empty;
    public string Course { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
}