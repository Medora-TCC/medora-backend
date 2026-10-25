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


    public string MeetingCode { get; private set; } = Nanoid.Generate(size: 12);

    public long? PatientConsentId { get; private set; }

    public UserConsent? PatientConsent { get; private set; }

    public const string DefaultPlatform = "Medora WEBRTC";

    /// <summary>
    /// Sala de uma teleconsulta recém-agendada. O Id da consulta só existe depois do commit,
    /// então o vínculo vai pela navegação e o EF preenche a chave.
    /// </summary>
    public static TeleAppointment For(Appointment appointment)
    {
        var teleAppointment = new TeleAppointment { AppointmentId = appointment.Id, Appointment = appointment };

        teleAppointment.SetTeleAppointmentDetails($"/teleconsulta/{teleAppointment.MeetingCode}", DefaultPlatform);

        return teleAppointment;
    }

    public void SetTeleAppointmentDetails(string meetingUrl, string platform)
    {
        if (string.IsNullOrWhiteSpace(meetingUrl))
            throw new ArgumentException("Meeting URL cannot be null or empty.");

        if (string.IsNullOrWhiteSpace(platform))
            throw new ArgumentException("Platform cannot be null or empty.");
        
        MeetingUrl = meetingUrl.Trim();
        Platform = platform.Trim();
    }

    public bool HasPatientConsent => PatientConsentId is not null || PatientConsent is not null;

    public void RegisterPatientConsent(UserConsent consent)
    {
        if (PatientConsentId is not null || PatientConsent is not null)
            throw new InvalidOperationException("O termo desta teleconsulta já foi aceito.");

        PatientConsent = consent;
    }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}
