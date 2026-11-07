using Bogus;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers;

public class RateFaker : Faker<Rate>
{
    private static readonly short[] Points = { 1, 2, 3, 4, 5 };
    private static readonly float[] Weights = { 0.05f, 0.05f, 0.10f, 0.30f, 0.50f };

    public RateFaker(Medora.Domain.Models.Doctor doctor, Patient patient) : base("pt_BR")
    {
        RuleFor(r => r.Doctor, _ => doctor);
        RuleFor(r => r.DoctorId, _ => doctor.Id);
        RuleFor(r => r.Patient, _ => patient);
        RuleFor(r => r.PatientId, _ => patient.Id);
        RuleFor(r => r.CreatedAt, f => DateTime.UtcNow.AddDays(-f.Random.Int(0, 365)));
        RuleFor(r => r.UpdatedAt, (f, r) => r.CreatedAt);

        FinishWith((f, r) => r.SetRatePoint(f.Random.WeightedRandom(Points, Weights)));
    }
}