using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Medora.Api.Tests.Seeding;

public static class ScenarioSeed
{
    private const string FirstScenarioEmail = "medico0.aprovado@medora.dev";
    private const string ForeignDoctorEmail = "medico.estrangeiro@medora.dev";

    public static async Task SeedScenarioDoctorsAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync(u => u.Email == FirstScenarioEmail))
            return;

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");

        var scenarios = new[]
        {
            (EmailVerified: true,  Status: DoctorStatus.Approved, Label: "aprovado"),
            (EmailVerified: false, Status: DoctorStatus.Approved, Label: "naoverificado"),
            (EmailVerified: true,  Status: DoctorStatus.Pending,  Label: "pendente"),
        };

        var scenarioDoctors = new List<Medora.Domain.Models.Doctor>();

        for (var i = 0; i < 12; i++)
        {
            var scenario = scenarios[i % scenarios.Length];

            var user = new UserFaker(doctorRole)
                .RuleFor(u => u.Email, $"medico{i}.{scenario.Label}@medora.dev")
                .RuleFor(u => u.IsEmailVerified, scenario.EmailVerified)
                .Generate();

            var person = new PersonFaker(user).Generate();

            var doctor = new DoctorFaker(doctorRole, person)
                .RuleFor(d => d.Status, scenario.Status)
                .Generate();

            // médicos aprovados definem o preço da teleconsulta; os demais ficam sem preço
            if (scenario.Status == DoctorStatus.Approved)
                doctor.SetTeleconsultationPrice(180m);

            scenarioDoctors.Add(doctor);
        }

        db.Doctors.AddRange(scenarioDoctors);
        await db.SaveChangesAsync();
    }


    public static async Task SeedForeignDoctorAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync(u => u.Email == ForeignDoctorEmail))
            return;

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var doctor = new DoctorFaker(doctorRole).Generate();
        var person = doctor.Person;

        person.User.Email = ForeignDoctorEmail;

        var foreigner = new Foreigner
        {
            PersonId = person.Id,
            Person = person,
            BirthCountry = "US",
        };
        foreigner.SetPassportDetails(
            passportNumber: "X12345678",
            passportIssuerCountry: "US",
            passportIssueDate: new DateOnly(2021, 3, 10),
            passportExpirationDate: new DateOnly(2031, 3, 9));

        person.SetIdentity(cpf: null, nationality: "US", foreigner: foreigner);
        person.SetBirthPlace(birthCity: "Boston", birthState: "MA", nationality: "US");
        person.ClearRg();

        db.Doctors.Add(doctor);
        await db.SaveChangesAsync();
    }

    public static async Task SeedPublicProfilesAsync(AppDbContext db)
    {
        var doctor = await db.Doctors
            .FirstOrDefaultAsync(d => d.Person.User.Email == "medico0.aprovado@medora.dev");

        if (doctor is null)
            return;

        if (await db.DoctorEducations.AnyAsync(e => e.DoctorId == doctor.Id))
            return;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var residencyArea = await db.RqeDoctors
            .Where(r => r.DoctorId == doctor.Id)
            .Select(r => r.Specialty.Name)
            .FirstOrDefaultAsync() ?? "Clínica Médica";

        residencyArea = CultureInfo.GetCultureInfo("pt-BR").TextInfo.ToTitleCase(residencyArea.ToLower());

        doctor.UpdateAbout(
            bio: "Atuo com foco em cuidado contínuo e prevenção, acompanhando cada paciente ao longo do tempo. " +
                 "Acredito em consultas sem pressa, com o plano de cuidado explicado passo a passo e espaço para todas as dúvidas.\n\n" +
                 "Atendo presencialmente e por telemedicina, sempre com o mesmo cuidado.",
            languages: ["pt", "en", "es"]);

        db.DoctorEducations.AddRange(
            DoctorEducation.Create(doctor.Id, EducationType.Graduation,
                "Universidade Federal do Paraná", "Medicina",
                new DateOnly(2008, 2, 1), new DateOnly(2013, 12, 1), today),

            DoctorEducation.Create(doctor.Id, EducationType.MedicalResidency,
                "Hospital de Clínicas da UFPR", $"Residência em {residencyArea}",
                new DateOnly(2014, 3, 1), new DateOnly(2017, 2, 1), today),

            DoctorEducation.Create(doctor.Id, EducationType.LatoSensu,
                "Associação Brasileira de Nutrologia", "Pós-graduação em Nutrologia",
                new DateOnly(2018, 8, 1), new DateOnly(2019, 12, 1), today),

            DoctorEducation.Create(doctor.Id, EducationType.Masters,
                "Universidade Federal de São Paulo", "Mestrado em Ciências da Saúde",
                new DateOnly(2022, 3, 1), null, today));

        db.DoctorExperiences.AddRange(
            DoctorExperience.Create(doctor.Id, "Médico assistente", "Clínica Vida Plena",
                "Curitiba - PR", new DateOnly(2019, 3, 1), null,
                "Atendimento ambulatorial e acompanhamento de pacientes com doenças crônicas.", today),

            DoctorExperience.Create(doctor.Id, "Plantonista", "Hospital Universitário Evangélico Mackenzie",
                "Curitiba - PR", new DateOnly(2017, 3, 1), new DateOnly(2020, 6, 1),
                null, today),

            DoctorExperience.Create(doctor.Id, "Médico de família", "Unidade de Saúde Mãe Curitibana",
                "Curitiba - PR", new DateOnly(2014, 2, 1), new DateOnly(2015, 12, 1),
                "Atenção primária e programas de prevenção na comunidade.", today));

        await db.SaveChangesAsync();
    }
}