using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile;

public record PublicDoctorHeader
{
    public Guid DoctorId { get; init; }
    public Guid UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public DoctorStatus Status { get; init; }
    public decimal? TeleconsultationPrice { get; init; }
    public DateTime? VerificationDate { get; init; }
}
