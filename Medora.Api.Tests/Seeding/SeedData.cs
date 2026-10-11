using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Infrastructure.Data;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Bogus;

namespace Medora.Api.Tests.Seeding;

public static class SeedData
{
    
    /// <summary>
    /// Apenas tabelas de configuração/domínio fixo (specialties, appointment types, etc.)
    /// Uso: subir a API rapidamente com o mínimo necessário pra não quebrar FKs.
    /// </summary>
    public static async Task SeedEssentialsAsync(AppDbContext db)
    {
        
        await SeedSpecialtiesAsync(db);
        await SeedRolesAsync(db);

        if (await db.Appointments.AnyAsync())
            return;
        await db.SaveChangesAsync();
    }
    
    /// <summary>
    /// Essentials + dados fake completos (médicos, pacientes, consultas).
    /// Uso: desenvolvimento local, testes de validação da consulta.
    /// </summary>
    public static async Task SeedMasterAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await SeedEssentialsAsync(db);
        
        //if (await db.Doctors.AnyAsync())
            //return;

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var patientRole = await db.Roles.FirstAsync(r => r.Name == "PATIENT");


        // 1) Cria os médicos (cada um já traz Person + User por dentro do faker)
        var doctors = new List<Doctor>();
        for (var i = 0; i < 5; i++)
            doctors.Add(new DoctorFaker(doctorRole).Generate());

        await db.Doctors.AddRangeAsync(doctors); // cascata: Doctor -> Person -> User -> ProfessionalRegistration
        await db.SaveChangesAsync();

        // 2) Cria os pacientes, mesma lógica
        var patients = new List<Patient>();
        for (var i = 0; i < 20; i++)
            patients.Add(new PatientFaker(patientRole).Generate());

        await db.Patients.AddRangeAsync(patients);
        await db.SaveChangesAsync();

        // 3) Reaproveita os médicos e pacientes já criados — não gera ninguém novo aqui
        var random = new Random();
        var appointments = new List<Appointment>();
        var teleAppointments = new List<TeleAppointment>();
        var statuses = new[]
        {
            AppointmentStatus.Scheduled, AppointmentStatus.Confirmed,
            AppointmentStatus.Completed, AppointmentStatus.Absent, AppointmentStatus.Canceled
        };
        var weights = new[] { 0.35f, 0.10f, 0.40f, 0.10f, 0.05f };
        var faker = new Faker();
        for (var i = 0; i < 50; i++)
        {
            var doctor = doctors[random.Next(doctors.Count)];
            var patient = patients[random.Next(patients.Count)];
            var type = random.Next(2) == 0 ? AvailabilityType.InPerson : AvailabilityType.Online;

            var status = faker.Random.WeightedRandom(statuses, weights);
            var appointment = new AppointmentFaker(doctor, patient, type, status).Generate();
            appointments.Add(appointment);

            if (type == AvailabilityType.Online)
                teleAppointments.Add(new TeleAppointmentFaker(appointment).Generate());
        }

        await db.Appointments.AddRangeAsync(appointments);
        await db.SaveChangesAsync(); // salva antes das TeleAppointments pra garantir Appointment.Id gerado

        await db.TeleAppointments.AddRangeAsync(teleAppointments);
        await db.SaveChangesAsync();
        
        // 4) Agenda dos médicos — reaproveita os médicos já criados, sem gerar ninguém novo
        var doctorSchedules = new List<DoctorSchedule>();
        var allWeekDays = Enum.GetValues<DayOfWeek>().Where(d => d != DayOfWeek.Sunday).ToArray();

        foreach (var doctor in doctors)
        {
            var chosenDays = allWeekDays.OrderBy(_ => random.Next()).Take(random.Next(2, 4));

            foreach (var day in chosenDays)
                doctorSchedules.Add(new DoctorScheduleFaker(doctor, day).Generate());
        }

        await db.DoctorSchedules.AddRangeAsync(doctorSchedules);
        await db.SaveChangesAsync();

        // 5) Especialidades e endereço (com localização) dos médicos, para a listagem e a busca por proximidade
        var specialties = await db.Specialties.ToListAsync();
        var rqeDoctors = new List<RqeDoctor>();
        var addresses = new List<Address>();

        foreach (var doctor in doctors)
        {
            var chosenSpecialties = specialties.OrderBy(_ => random.Next()).Take(random.Next(1, 3));

            foreach (var specialty in chosenSpecialties)
                rqeDoctors.Add(new RqeDoctorFaker(doctor, specialty).Generate());

            addresses.Add(new AddressFaker(doctor).Generate());
        }

        var rates = appointments
    .Where(a => a.Status == AppointmentStatus.Completed) 
    .DistinctBy(a => (a.DoctorId, a.PatientId))
    .Where(_ => random.NextDouble() < 0.7)                
    .Select(a => new RateFaker(a.Doctor, a.Patient).Generate())
    .ToList();
        await db.Rates.AddRangeAsync(rates);

        await db.RqeDoctors.AddRangeAsync(rqeDoctors);
        await db.Addresses.AddRangeAsync(addresses);
        await db.SaveChangesAsync();

    }
    

    private static async Task SeedSpecialtiesAsync(AppDbContext db)
    {
        var existing = (await db.Specialties
                .Select(s => s.Name)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);


        var specialtiesToAdd = TestSpecialties.All
            .Where(s => !existing.Contains(s.Name))
            .ToList();
        
        if(specialtiesToAdd.Count == 0)
            return;
        
        await db.Specialties.AddRangeAsync(specialtiesToAdd);
        await db.SaveChangesAsync();
    }

    private static async Task SeedRolesAsync(AppDbContext db)
    {
        var existing = (await db.Roles
                .Select(s => s.Name)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);


        var rolesToAdd = TestRoles.AllRoles
            .Where(s => !existing.Contains(s.Name))
            .ToList();
        
        if(rolesToAdd.Count == 0)
            return;
        
        await db.Roles.AddRangeAsync(rolesToAdd);
        await db.SaveChangesAsync();
    }
}