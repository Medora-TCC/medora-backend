using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;

public record PublicProfileResponse(
    string? Bio,
    IReadOnlyList<string> Languages,
    IReadOnlyList<EducationItem> Educations,
    IReadOnlyList<ExperienceItem> Experiences);