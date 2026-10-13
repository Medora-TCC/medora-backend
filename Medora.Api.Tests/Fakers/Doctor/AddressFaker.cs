using Bogus;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers.Doctor;

public class AddressFaker : Faker<Address>
{
    // Bairros de Curitiba com coordenada aproximada, para a busca por proximidade ter dados reais
    private static readonly (string Neighborhood, double Latitude, double Longitude)[] Neighborhoods =
    [
        ("Centro", -25.4296, -49.2713),
        ("Água Verde", -25.4483, -49.2856),
        ("Batel", -25.4419, -49.2895),
        ("Bigorrilho", -25.4344, -49.2967),
        ("Cabral", -25.4078, -49.2525),
        ("Portão", -25.4746, -49.2955),
        ("Boqueirão", -25.5025, -49.2386),
        ("Santa Felicidade", -25.3986, -49.3315)
    ];

    public AddressFaker(Medora.Domain.Models.Doctor doctor) : base("pt_BR")
    {
        RuleFor(a => a.Doctor, f => doctor);
        RuleFor(a => a.DoctorId, (f, a) => a.Doctor.Id);
        RuleFor(a => a.CreatedAt, f => DateTime.UtcNow);
        RuleFor(a => a.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, a) =>
        {
            var neighborhood = f.PickRandom(Neighborhoods);

            a.SetAddress(
                street: f.Address.StreetName(),
                number: f.Random.Number(1, 3000).ToString(),
                neighborhood: neighborhood.Neighborhood,
                city: "Curitiba",
                state: "PR",
                postalCode: f.Random.Number(80000000, 82999999).ToString(),
                completement: string.Empty);

            // Pequena variação (~500 m) para os médicos do mesmo bairro não ficarem no mesmo ponto
            a.SetLocation(
                neighborhood.Latitude + f.Random.Double(-0.005, 0.005),
                neighborhood.Longitude + f.Random.Double(-0.005, 0.005));
        });
    }
}
