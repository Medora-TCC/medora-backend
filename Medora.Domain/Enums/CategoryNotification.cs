using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Enums;

public enum CategoryNotification
{
    AppointmentRemminder,
    SystemAlert,
    TermUpdated,
    AppointmentConfirmed,
    AppointmentCanceled,
    AppointmentRescheduleNeeded,
    PaymentApproved,
    PaymentRefunded,
    AppointmentCompleted
}
