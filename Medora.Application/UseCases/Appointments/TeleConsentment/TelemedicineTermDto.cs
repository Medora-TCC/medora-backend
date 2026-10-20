using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Appointments.TeleConsentment;

public record TelemedicineTermDto(long Id, string Title, string Content, string Version);

