using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;

public record ProfessionalDataResponse(
    DoctorStatus Status,
    IReadOnlyList<ProfessionalRegistrationItem> Registrations);