using Bogus;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers;

public class AppointmentFaker : Faker<Appointment>
{
    public Medora.Domain.Models.Doctor Doctor { get; }
    public Patient Patient { get; }

    public AppointmentFaker(Medora.Domain.Models.Doctor doctor, Patient patient, AvailabilityType? type = null) : base("pt_BR")
    {
        Doctor = doctor;
        Patient = patient;

        CustomInstantiator(f =>
        {
            var start = new DateTimeOffset(f.Date.Soon(30).ToUniversalTime());

            var appointmentType = type ?? f.PickRandom(AvailabilityType.InPerson, AvailabilityType.Online);

            return Appointment.Schedule(
                patientId: patient.Id,
                doctorId: doctor.Id,
                startDateTime: start,
                endDateTime: start.AddMinutes(30),
                type: appointmentType,
                timeZoneId: DoctorSchedule.DefaultTimeZoneId);
        });

        RuleFor(a => a.Doctor, f => Doctor);
        RuleFor(a => a.Patient, f => Patient);
        RuleFor(a => a.CreatedAt, f => DateTime.UtcNow);
        RuleFor(a => a.UpdatedAt, f => DateTime.UtcNow);
    }
}
