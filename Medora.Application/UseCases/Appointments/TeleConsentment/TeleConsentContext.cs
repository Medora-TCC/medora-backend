using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Appointments.TeleConsentment;

public record TeleConsentContext
{
    public Guid PatientId { get; init; }
    public Guid DoctorId { get; init; }
    public AppointmentStatus Status { get; init; }
    public long? PatientConsentId { get; init; }
    public DateTime? AcceptedAt { get; init; }
}
