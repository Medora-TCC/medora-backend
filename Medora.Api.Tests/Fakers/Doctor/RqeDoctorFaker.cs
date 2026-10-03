using Bogus;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers.Doctor;

public class RqeDoctorFaker : Faker<RqeDoctor>
{
    public RqeDoctorFaker(Medora.Domain.Models.Doctor doctor, Specialty specialty) : base("pt_BR")
    {
        RuleFor(r => r.Doctor, f => doctor);
        RuleFor(r => r.DoctorId, (f, r) => r.Doctor.Id);
        RuleFor(r => r.Specialty, f => specialty);
        RuleFor(r => r.SpecialtyId, (f, r) => r.Specialty.Id);
        RuleFor(r => r.CreatedAt, f => DateTime.UtcNow);
        RuleFor(r => r.UpdatedAt, f => DateTime.UtcNow);

        FinishWith((f, r) => r.SetRqeCode(f.Random.Number(10000, 99999).ToString()));
    }
}
