using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Appointments.TeleConsentment;

public record TelemedicineConsentStatusOutput(
    bool Accepted,
    bool CanAccept,
    DateTime? AcceptedAt,
    ConsentTermDto? Term);