using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard.Dtos;

public record ContextDoctor
{
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = string.Empty;
    public string? TimeZoneId { get; init; }
    public DoctorStatus Status { get; init; }
    public DateTime? VerificationDate { get; init; }
}
