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
    }


    /// <summary>
    /// Essentials + dados fake completos (médicos, pacientes, consultas).
    /// Uso: desenvolvimento local, testes de validação da consulta.
    /// </summary>
    public static async Task SeedMasterAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await SeedEssentialsAsync(db);
        await ScenarioSeed.SeedScenarioDoctorsAsync(db);
        await ScenarioSeed.SeedForeignDoctorAsync(db);

        if (await db.Appointments.AnyAsync())
        {
            // o master já rodou antes; o cenário de repasse e a cobertura de especialidades ainda podem entrar num banco existente
            await PayoutScenarioSeed.SeedAsync(db);
            await SeedSpecialtyCoverageAsync(db);
            return;
        }

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var patientRole = await db.Roles.FirstAsync(r => r.Name == "PATIENT");

        // 1) Médicos aleatórios
        var doctors = new List<Doctor>();
        for (var i = 0; i < 5; i++)
            doctors.Add(new DoctorFaker(doctorRole).Generate());

        var telemedicineTerm = new ConsentTerm();
        telemedicineTerm.SetConsentTerm(
            title: "Termo de Consentimento para Telemedicina",
            content: "Texto do termo de consentimento livre e esclarecido para teleconsulta.",
            version: "1.0",
            type: ConsentTermType.Telemedicine);

        await db.ConsentTerms.AddAsync(telemedicineTerm);
        await db.SaveChangesAsync();

        // Preço da teleconsulta definido pelo médico; o último fica sem preço de propósito (cai no valor padrão da configuração)
        var teleconsultationPrices = new[] { 120m, 150m, 200m, 250m };
        for (var i = 0; i < doctors.Count - 1; i++)
            doctors[i].SetTeleconsultationPrice(teleconsultationPrices[i % teleconsultationPrices.Length]);

        await db.Doctors.AddRangeAsync(doctors); // cascata: Doctor -> Person -> User -> ProfessionalRegistration
        await db.SaveChangesAsync();

        // 1.1) O médico de cenário também recebe consultas, pra ter um login conhecido com dados
        var scenarioDoctor = await db.Doctors
            .Include(d => d.Person)
            .FirstAsync(d => d.Person.User.Email == "medico0.aprovado@medora.dev");
        doctors.Add(scenarioDoctor);

        // 2) Pacientes
        var patients = new List<Patient>();
        for (var i = 0; i < 20; i++)
            patients.Add(new PatientFaker(patientRole).Generate());

        await db.Patients.AddRangeAsync(patients);
        await db.SaveChangesAsync();

        // 3) Consultas: um volume parecido pra cada médico
        var random = new Random();
        var faker = new Faker();
        var appointments = new List<Appointment>();
        var teleAppointments = new List<TeleAppointment>();

    


        var statuses = new[]
        {
        AppointmentStatus.Scheduled, AppointmentStatus.Confirmed,
        AppointmentStatus.Completed, AppointmentStatus.Absent, AppointmentStatus.Canceled
    };
        var weights = new[] { 0.35f, 0.10f, 0.40f, 0.10f, 0.05f };

        foreach (var doctor in doctors)
        {
            for (var i = 0; i < 40; i++)
            {
                var patient = patients[random.Next(patients.Count)];
                var type = random.Next(2) == 0 ? AvailabilityType.InPerson : AvailabilityType.Online;
                var status = faker.Random.WeightedRandom(statuses, weights);

                var appointment = new AppointmentFaker(doctor, patient, type, status).Generate();

                if (type == AvailabilityType.Online)
                    appointment.SetPrice(doctor.TeleconsultationPrice ?? DefaultTeleconsultationPrice);

                appointments.Add(appointment);

                if (type == AvailabilityType.Online)
                    teleAppointments.Add(new TeleAppointmentFaker(appointment).Generate());
            }
        }

        await db.Appointments.AddRangeAsync(appointments);
        await db.SaveChangesAsync(); // salva antes das TeleAppointments pra garantir Appointment.Id gerado

        await db.TeleAppointments.AddRangeAsync(teleAppointments);
        await db.SaveChangesAsync();

        foreach (var tele in teleAppointments)
        {
            var appointment = tele.Appointment;

            if (appointment.Status is not (AppointmentStatus.Completed or AppointmentStatus.Absent))
                continue;

            var consent = new UserConsent();
            consent.AcceptTerm(
                userId: appointment.Patient.Person.UserId,
                termId: telemedicineTerm.Id,
                ipAddress: faker.Internet.Ip(),
                userAgent: faker.Internet.UserAgent());

            tele.RegisterPatientConsent(consent);
        }

        await db.SaveChangesAsync();

        // 3.1) Pagamentos das teleconsultas, em todos os estados do fluxo
        await SeedPaymentsAsync(db, appointments.Where(a => a.Type == AvailabilityType.Online).ToList(), random);

        // 4) Agenda dos médicos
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

        // 5) Especialidades e endereço dos médicos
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

        // 6) Avaliações: só de consultas concluídas, uma por par médico/paciente
        var rates = appointments
            .Where(a => a.Status == AppointmentStatus.Completed)
            .DistinctBy(a => (a.DoctorId, a.PatientId))
            .Where(_ => random.NextDouble() < 0.7)
            .Select(a => new RateFaker(a.Doctor, a.Patient).Generate())
            .ToList();

        await db.RqeDoctors.AddRangeAsync(rqeDoctors);
        await db.Addresses.AddRangeAsync(addresses);
        await db.Rates.AddRangeAsync(rates);
        await db.SaveChangesAsync();

        // 7) Cenário conhecido para demonstrar confirmação, conclusão, relato e repasse
        await PayoutScenarioSeed.SeedAsync(db);

        // 8) Toda especialidade com pelo menos um médico
        await SeedSpecialtyCoverageAsync(db);
    }

    /// <summary>
    /// Dá pelo menos um médico aprovado a cada especialidade, para a home do app encher as páginas de especialidades
    /// sem card que abra uma busca vazia. Só cria RQE para especialidade ainda sem médico, então pode rodar de novo.
    /// </summary>
    private static async Task SeedSpecialtyCoverageAsync(AppDbContext db)
    {
        var uncovered = await db.Specialties
            .Where(s => s.DeletedAt == null)
            .Where(s => !db.RqeDoctors.Any(r =>
                r.SpecialtyId == s.Id
                && r.DeletedAt == null
                && r.Doctor.DeletedAt == null
                && r.Doctor.Status == DoctorStatus.Approved))
            .OrderBy(s => s.Name)
            .ToListAsync();

        var doctors = await db.Doctors
            .Where(d => d.DeletedAt == null && d.Status == DoctorStatus.Approved)
            .OrderBy(d => d.Id)
            .ToListAsync();

        if (uncovered.Count == 0 || doctors.Count == 0)
            return;

        // o índice único (médico, especialidade) vale também para RQE apagado
        var existingPairs = (await db.RqeDoctors
                .Select(r => new { r.DoctorId, r.SpecialtyId })
                .ToListAsync())
            .Select(r => (r.DoctorId, r.SpecialtyId))
            .ToHashSet();

        var rqeDoctors = new List<RqeDoctor>();
        var next = 0;

        foreach (var specialty in uncovered)
        {
            // rodízio entre os médicos para ninguém acumular especialidade demais
            var doctor = Enumerable.Range(0, doctors.Count)
                .Select(offset => doctors[(next + offset) % doctors.Count])
                .FirstOrDefault(d => !existingPairs.Contains((d.Id, specialty.Id)));

            if (doctor is null)
                continue;

            next = (doctors.IndexOf(doctor) + 1) % doctors.Count;
            rqeDoctors.Add(new RqeDoctorFaker(doctor, specialty).Generate());
        }

        await db.RqeDoctors.AddRangeAsync(rqeDoctors);
        await db.SaveChangesAsync();
    }


    /// <summary>
    /// Preço usado no seed para médicos sem preço próprio (mesmo valor do Payment:DefaultTeleconsultationPrice de desenvolvimento).
    /// </summary>
    private const decimal DefaultTeleconsultationPrice = 150m;

    /// <summary>
    /// Distribui as teleconsultas por cenários de pagamento. Os ids de gateway são fictícios ("seed_..."):
    /// capturar, cancelar ou estornar essas consultas contra o Mercado Pago real vai falhar, porque o pedido não existe lá.
    /// </summary>
    private static async Task SeedPaymentsAsync(AppDbContext db, List<Appointment> onlineAppointments, Random random)
    {
        var brands = new[] { "visa", "master", "elo" };
        var payments = new List<Payment>();

        for (var i = 0; i < onlineAppointments.Count; i++)
        {
            var appointment = onlineAppointments[i];

            if (appointment.Status != AppointmentStatus.Scheduled)
            {
                var settled = CreateSeedPayment(appointment, brands, random);

                if (appointment.Status is AppointmentStatus.Confirmed or AppointmentStatus.Completed)
                    settled.Capture();
                else if (appointment.Status is AppointmentStatus.Absent)
                {
                    // paciente que falta é reembolsado: o médico não recebe por consulta não realizada
                    settled.Capture();
                    settled.Refund(RefundReason.PatientNoShow);
                }
                else if (appointment.Status is AppointmentStatus.Canceled)
                    settled.Cancel();

                payments.Add(settled);
                continue;
            }

            var scenario = i % 6;
            if (scenario is 0 or 5)
                continue;

            var payment = CreateSeedPayment(appointment, brands, random);

            switch (scenario)
            {
                case 1:
                    appointment.ChangeStatus(AppointmentStatus.AwaitingConfirmation);
                    break;

                case 2:
                    payment.Capture();
                    appointment.ChangeStatus(AppointmentStatus.Confirmed);
                    break;

                case 3:
                    payment.Cancel();
                    appointment.Cancel();
                    break;

                case 4:
                    payment.Capture();
                    payment.Refund(RefundReason.PatientCancellation);
                    appointment.Cancel();
                    break;
            }

            payments.Add(payment);
        }

        await db.Payments.AddRangeAsync(payments);
        await db.SaveChangesAsync();
    }

    private static Payment CreateSeedPayment(Appointment appointment, string[] brands, Random random) =>
        Payment.CreateAuthorized(
            appointment.Id,
            appointment.Price,
            $"seed_{Guid.NewGuid():N}",
            brands[random.Next(brands.Length)],
            random.Next(1000, 9999).ToString(),
            random.Next(1, 4));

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