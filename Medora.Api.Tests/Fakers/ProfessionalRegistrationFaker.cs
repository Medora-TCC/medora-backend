using Bogus;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers;

public class ProfessionalRegistrationFaker : Faker<ProfessionalRegistration>
{
    public ProfessionalRegistrationFaker(Medora.Domain.Models.Doctor doctor) : base ("pt_BR")
    {

        RuleFor(pr => pr.Doctor, f => doctor);
        RuleFor(pr => pr.DoctorId, (f, pr) => pr.Doctor.Id);
        RuleFor(pr => pr.CreatedAt, f => DateTime.UtcNow);
        RuleFor(pr => pr.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, pr) =>
        {
            pr.SetRegistration(
                councilType: f.PickRandom<CouncilType>(),
                councilNumber: f.Random.Number(10000, 999999).ToString(),
                councilState: f.Address.StateAbbr());
        });
    }
}