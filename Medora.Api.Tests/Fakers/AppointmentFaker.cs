using Bogus;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers;

public class AppointmentFaker : Faker<Appointment>
{
    public Medora.Domain.Models.Doctor Doctor { get; }
    public Patient Patient { get; }

    public AppointmentFaker(
    Medora.Domain.Models.Doctor doctor,
    Patient patient,
    AvailabilityType? type = null,
    AppointmentStatus status = AppointmentStatus.Scheduled) : base("pt_BR")
    {
        Doctor = doctor;
        Patient = patient;

        var isPast = status is AppointmentStatus.Completed or AppointmentStatus.Absent;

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

        RuleFor(a => a.StartDateTime, (f, a) => isPast
            ? new DateTimeOffset(f.Date.Recent(60).ToUniversalTime())
            : a.StartDateTime);
        RuleFor(a => a.EndDateTime, (f, a) => a.StartDateTime.AddMinutes(30));

        RuleFor(a => a.CreatedAt, (f, a) => isPast ? a.StartDateTime.UtcDateTime.AddDays(-7) : DateTime.UtcNow);
        RuleFor(a => a.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, a) =>
        {
            switch (status)
            {
                case AppointmentStatus.Confirmed:
                    a.Confirm();
                    break;
                case AppointmentStatus.Completed:
                    a.Confirm();
                    a.Complete();
                    break;
                case AppointmentStatus.Absent:
                    a.Confirm();
                    a.MarkAbsent();
                    break;
                case AppointmentStatus.Canceled:
                    a.Cancel();
                    break;
            }
        });
    }
}
