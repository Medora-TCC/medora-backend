using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Enums;

public enum RefundReason
{
    PlatformFailure,
    PatientCancellation,
    AdministrativeDecision,
    PatientNoShow,
    PatientIssue
}