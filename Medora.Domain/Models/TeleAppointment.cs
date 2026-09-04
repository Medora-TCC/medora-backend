using Medora.Domain.Interfaces;
using NanoidDotNet;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class TeleAppointment : IAuditable, ISoftDeletable
{
    public required long AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    public string MeetingUrl { get; private set; } = null!;

    public string Platform { get; private set; } = null!;

    public bool IsTermDoctorAccepted { get; private set; }

    public bool IsTermPatientAccepted { get; private set; }

    public string MeetingCode { get; private set; } = Nanoid.Generate(size: 12);

    public void SetTeleAppointmentDetails(string meetingUrl, string platform, bool isTermDoctorAccepted, bool isTermPatientAccepted)
    {
        if (string.IsNullOrWhiteSpace(meetingUrl))
            throw new ArgumentException("Meeting URL cannot be null or empty.");

        if (string.IsNullOrWhiteSpace(platform))
            throw new ArgumentException("Platform cannot be null or empty.");
        
        MeetingUrl = meetingUrl.Trim();
        Platform = platform.Trim();
    }

    public void AcceptDoctorTerms()
    {
        IsTermDoctorAccepted = true;
    }
    public void AcceptPatientTerms()
    {
        IsTermPatientAccepted = true;
    }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}
