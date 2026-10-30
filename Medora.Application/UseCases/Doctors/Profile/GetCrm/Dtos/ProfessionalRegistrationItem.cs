using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;

public record ProfessionalRegistrationItem
{
    public long Id { get; init; }
    public CouncilType CouncilType { get; init; }
    public string CouncilNumber { get; init; } = string.Empty;
    public string CouncilState { get; init; } = string.Empty;
}