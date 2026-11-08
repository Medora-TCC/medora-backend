using Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;
using Medora.Application.UseCases.Rates.GetAvaregeRate;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile.Response;

public record DoctorPublicPageResponse(
    Guid Id,
    string Name,
    IReadOnlyList<ProfessionalRegistrationItem> Registrations,
    IReadOnlyList<PublicSpecialtyItem> Specialties,
    string? Bio,
    IReadOnlyList<string> Languages,
    RatesAverageAndTotalResponse Rating,
    PublicModalities Modalities,
    decimal? TeleconsultationPrice,
    PublicAddressItem? Address,
    IReadOnlyList<PublicEducationItem> Educations,
    IReadOnlyList<PublicExperienceItem> Experiences);