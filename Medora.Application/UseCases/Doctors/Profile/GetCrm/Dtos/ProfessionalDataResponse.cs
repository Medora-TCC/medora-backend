using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;

public record ProfessionalDataResponse(
    DoctorStatus Status,
    IReadOnlyList<ProfessionalRegistrationItem> Registrations,
    // data da última confirmação do CRM/RQE no conselho (UTC); nula se nunca houve
    DateTime? VerificationDate,
    // selo calculado a partir da data acima; nulo se nunca houve verificação
    VerificationBadge? VerificationBadge);