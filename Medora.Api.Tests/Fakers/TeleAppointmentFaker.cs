using Bogus;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers;

public class TeleAppointmentFaker : Faker<TeleAppointment>
{
    public Appointment Appointment { get; }

    public TeleAppointmentFaker(Appointment appointment)
    {
        Appointment = appointment;

        RuleFor(t => t.Appointment, f => Appointment);
        RuleFor(t => t.AppointmentId, (f, t) => t.Appointment.Id);
        RuleFor(t => t.CreatedAt, f => DateTime.UtcNow);
        RuleFor(t => t.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, t) =>
        {
            t.SetTeleAppointmentDetails(
                meetingUrl: $"https://meet.medora.dev/{f.Random.AlphaNumeric(10)}",
                platform: f.PickRandom("Jitsi", "Daily.co", "WebRTC Custom"),
                isTermDoctorAccepted: false,
                isTermPatientAccepted: false);
        });
    }
}