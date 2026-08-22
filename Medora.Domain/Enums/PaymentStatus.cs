using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Enums;

public enum PaymentStatus
{
    Pending,
    Authorized,
    Captured,
    Cancelled,
    Refunded,
    Failed
}