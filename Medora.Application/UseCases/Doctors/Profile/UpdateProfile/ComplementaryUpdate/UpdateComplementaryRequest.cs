using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.UpdateProfile.ComplementaryUpdate;

public record UpdateComplementaryRequest(
    bool IsMotherUnknown,
    string? MothersName,
    string? BirthCity,
    string? BirthState,
    string? Rg,
    string? RgIssuer,
    string? RgIssuerState,
    string? RgIssueDate);
