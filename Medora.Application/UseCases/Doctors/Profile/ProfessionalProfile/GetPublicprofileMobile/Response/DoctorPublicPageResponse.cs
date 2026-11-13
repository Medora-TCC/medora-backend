using Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;
using Medora.Application.UseCases.Rates.GetAverageRate;
using Medora.Domain.Enums;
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
    IReadOnlyList<PublicExperienceItem> Experiences,
    // data da última confirmação do CRM/RQE no conselho (UTC); nula se nunca houve
    DateTime? VerificationDate,
    // selo calculado a partir da data acima; nulo se nunca houve verificação
    VerificationBadge? VerificationBadge);