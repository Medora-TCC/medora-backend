using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Dashboard;

public record DoctorStatusCount
{
    public string Status { get; init; } = string.Empty;
    public long Count { get; init; }
}