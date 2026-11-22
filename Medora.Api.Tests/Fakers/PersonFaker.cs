using Bogus;
using Bogus.Extensions.Brazil;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Person = Medora.Domain.Models.Person;

namespace Medora.Api.Tests.Fakers;

public class PersonFaker : Faker<Person>
{
    private static readonly string[] RgIssuers = { "SSP", "SESP", "IFP", "DETRAN", "PC" };
    
    public PersonFaker(User user) : base ("pt_BR")
    {

        RuleFor(p => p.User, f => user);
        RuleFor(p => p.UserId, (f, p) => p.User.Id);
        RuleFor(p => p.FullName, f =>
            UserFaker.GeneratedNames.TryGetValue(user, out var name) && !string.IsNullOrWhiteSpace(name)
                ? name
                : f.Name.FullName());
        RuleFor(p => p.BirthDate, f => DateOnly.FromDateTime(f.Date.Past(60, DateTime.Today.AddYears(-18))));
        RuleFor(p => p.Sex, f => f.PickRandom<Sex>());
        RuleFor(p => p.Race, _ => Race.None); // raça/cor saiu do cadastro
        RuleFor(p => p.Phone, f => f.Phone.PhoneNumber("##9########"));
        RuleFor(p => p.TimeZoneId , f => "America/Sao_Paulo");
        RuleFor(p => p.CreatedAt, f => DateTime.UtcNow);
        RuleFor(p => p.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, p) =>
        {
            p.SetIdentity(cpf: f.Cpf(), nationality: "BR", foreigner: null);
            p.SetBirthPlace(birthCity: f.Address.City(), birthState: f.Address.StateAbbr(), nationality: "BR");

            var rgState = p.BirthState;
            
            p.SetRg(
                rg: f.Random.ReplaceNumbers("#########"),
                rgIssuer: f.PickRandom(RgIssuers),
                rgIssuerState: rgState,
                rgIssueDate: DateOnly.FromDateTime(f.Date.Past(20, DateTime.Today.AddYears(-1)))
                );
            user.Person = p; // fecha o outro lado da relação bidirecional
        });
    }
}