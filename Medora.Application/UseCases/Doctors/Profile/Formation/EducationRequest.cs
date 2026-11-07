using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.Formation;

public record EducationRequest(
    EducationType Type,
    string Institution,
    string Course,
    string StartDate,
    string? EndDate);
