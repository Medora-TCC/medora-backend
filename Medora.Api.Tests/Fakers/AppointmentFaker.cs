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

        RuleFor(a => a.Doctor, f => Doctor);
        RuleFor(a => a.DoctorId, (f, a) => a.Doctor.Id);
        RuleFor(a => a.Patient, f => Patient);
        RuleFor(a => a.PatientId, (f, a) => a.Patient.Id);
        RuleFor(a => a.CreatedAt, f => DateTime.UtcNow);
        RuleFor(a => a.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, a) =>
        {
            var start = f.Date.Soon(30).ToUniversalTime();
            var end = start.AddMinutes(30);
            var appointmentType = type ?? f.PickRandom<AvailabilityType>();

            // se o tipo for presencial, a validação de domínio exige endereço não vazio
            var locationAddress = appointmentType == AvailabilityType.InPerson
                ? f.Address.FullAddress()
                : string.Empty;

            a.SetAppointmentDetails(
                startDateTime: new DateTimeOffset(start),
                endDateTime: new DateTimeOffset(end),
                status: AppointmentStatus.Scheduled,
                type: appointmentType,
                locationAddress: locationAddress);
        });
    }
}