using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Appointments.TeleConsentment;

public class TelemedicineConsentRules
{
    public static readonly AppointmentStatus[] AllowedStatuses =
        [AppointmentStatus.Scheduled, AppointmentStatus.AwaitingConfirmation, AppointmentStatus.Confirmed];

}
