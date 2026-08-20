using Bogus;
using Bogus.DataSets;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers;

public class UserFaker : Faker<User>
{
    public UserFaker(Role role)
    {

        RuleFor(u => u.Email, f => f.Internet.Email());
        RuleFor(u => u.HashedPassword, f => "medico123");
        RuleFor(u => u.IsActive, f => true);
        RuleFor(u => u.IsEmailVerified, f => true);
        RuleFor(u => u.CreatedAt, f => DateTime.UtcNow);
        RuleFor(u => u.UpdatedAt, f => DateTime.UtcNow);
        
        FinishWith((f,u) => u.SetRole(role));
    }
}