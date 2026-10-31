using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;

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
}