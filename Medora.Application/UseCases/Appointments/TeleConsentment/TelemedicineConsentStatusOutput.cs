using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Appointments.TeleConsentment;

public record TelemedicineConsentStatusOutput(
    bool Accepted,
    DateTimeOffset? AcceptedAt,
    TelemedicineTermDto? Term);
