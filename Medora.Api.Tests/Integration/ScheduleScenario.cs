using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;

namespace Medora.Api.Tests.Integration;

/// <summary>
/// Médico com agenda conhecida e um paciente, usados pelos testes de agenda e de agendamento.
/// Toda terça das 08:00 às 12:00 é presencial; em <see cref="Tuesday"/> há também uma regra
/// online das 10:00 às 14:00 e um bloqueio das 11:00 às 11:30.
/// </summary>
public static class ScheduleScenario
{
    public const string TimeZoneId = DoctorSchedule.DefaultTimeZoneId;

    public static readonly DateOnly Tuesday = new(2026, 8, 18);

    public static async Task<(Doctor Doctor, Patient Patient)> SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var patientRole = await db.Roles.FirstAsync(r => r.Name == "PATIENT");

        var doctor = new DoctorFaker(doctorRole).Generate();
        var patient = new PatientFaker(patientRole).Generate();

        var recurring = NewSchedule(doctor);
        recurring.SetRecurringAvailability(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(12, 0), 30,
            new DateOnly(2026, 1, 1), null, AvailabilityType.InPerson, TimeZoneId);

        var online = NewSchedule(doctor);
        online.SetSpecificAvailability(Tuesday, new TimeOnly(10, 0), new TimeOnly(14, 0), 30, AvailabilityType.Online, TimeZoneId);

        var block = NewSchedule(doctor);
        block.SetBlock(Tuesday, new TimeOnly(11, 0), new TimeOnly(11, 30), TimeZoneId);

        db.Doctors.Add(doctor);
        db.Patients.Add(patient);
        db.DoctorSchedules.AddRange(recurring, online, block);
        await db.SaveChangesAsync();

        return (doctor, patient);
    }

    public static DoctorSchedule NewSchedule(Doctor doctor) =>
        new() { Doctor = doctor, DoctorId = doctor.Id, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
}
