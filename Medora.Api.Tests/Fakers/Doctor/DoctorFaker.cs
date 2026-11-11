using Bogus;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Person = Medora.Domain.Models.Person;

namespace Medora.Api.Tests.Fakers.Doctor;

public class DoctorFaker : Faker<Medora.Domain.Models.Doctor>
{

    public DoctorFaker(Role doctorRole, Person? person = null) : base("pt_BR")
    {

        RuleFor(d => d.Person, f => person ?? new PersonFaker(new UserFaker(doctorRole).Generate()).Generate());
        RuleFor(d => d.PersonId, (f, d) => d.Person.Id);
        RuleFor(d => d.Status, f => DoctorStatus.Approved);
        RuleFor(d => d.CreatedAt, f => DateTime.UtcNow);
        RuleFor(d => d.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, d) =>
        {
            var registration = new ProfessionalRegistrationFaker(d).Generate();
            d.ProfessionalRegistration.Add(registration);
            d.Person.Doctor = d; // fecha mais uma relação bidirecional (Person.Doctor)
            d.MarkCredentialsVerified(DateTime.UtcNow); // como no cadastro real, que já confirma o CRM
        });
    }
    
}