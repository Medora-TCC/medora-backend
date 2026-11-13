using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile.Response;

public record PublicExperienceItem(
    long Id,
    string Position, 
    string Organization, 
    string? Location,
    string StartDate, 
    string? EndDate, 
    string? Description);