using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Dashboard;


public record CredentialsOverview(
    CredentialsLadder Ladder,
    IReadOnlyList<DoctorStatusCount> ByStatus,
    IReadOnlyList<DoctorNeedingAttention> NeedingAttention);