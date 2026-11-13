using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile.Response;

public record PublicEducationItem(
    long Id,
    EducationType Type, 
    string Course, 
    string Institution,
    string StartDate, 
    string? EndDate, 
    string? Disclaimer);
