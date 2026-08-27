using Bogus;
using Medora.Domain.Models;
using Person = Medora.Domain.Models.Person;

namespace Medora.Api.Tests.Fakers;

public class PatientFaker : Faker<Patient>
{
    public PatientFaker(Role patientRole, Person? person = null) : base ("pt_BR")
    {
        RuleFor(p => p.Person, f => person ?? new PersonFaker(new UserFaker(patientRole).Generate()).Generate());
        RuleFor(p => p.PersonId, (f, p) => p.Person.Id);
        RuleFor(p => p.CreatedAt, f => DateTime.UtcNow);
        RuleFor(p => p.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, p) =>
        {
            p.SetCnsNumber(f.Random.ReplaceNumbers("###############")); // 15 dígitos
            p.Person.Patient = p; // fecha a relação bidirecional Person.Patient
        });
    }
}