using Bogus;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Person = Medora.Domain.Models.Person;

namespace Medora.Api.Tests.Fakers;

public class PersonFaker : Faker<Person>
{
    public PersonFaker(User user)
    {

        RuleFor(p => p.User, f => user);
        RuleFor(p => p.UserId, (f, p) => p.User.Id);
        RuleFor(p => p.FullName, f => f.Name.FullName());
        RuleFor(p => p.BirthDate, f => DateOnly.FromDateTime(f.Date.Past(60, DateTime.Today.AddYears(-18))));
        RuleFor(p => p.Sex, f => f.PickRandom<Sex>());
        RuleFor(p => p.Race, f => f.PickRandom<Race>());
        RuleFor(p => p.Phone, f => f.Phone.PhoneNumber("##9########"));
        RuleFor(p => p.CreatedAt, f => DateTime.UtcNow);
        RuleFor(p => p.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, p) =>
        {
            p.SetIdentity(cpf: f.Cpf(), nationality: "BR", foreigner: null);
            p.SetBirthPlace(birthCity: f.Address.City(), birthState: f.Address.StateAbbr(), nationality: "BR");
            user.Person = p; // fecha o outro lado da relação bidirecional
        });
    }
}