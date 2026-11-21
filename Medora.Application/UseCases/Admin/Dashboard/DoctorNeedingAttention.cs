using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Dashboard;

public record DoctorNeedingAttention
{
    public Guid DoctorId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string VerificationStatus { get; init; } = string.Empty;
    public DateTime? VerificationDate { get; init; }
}
