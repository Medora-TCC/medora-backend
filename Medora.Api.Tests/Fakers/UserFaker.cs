using Bogus;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Models;
using Medora.Infrastructure.Security;

namespace Medora.Api.Tests.Fakers;

public class UserFaker : Faker<User>
{
    private const string DefaultTestPassword = "teste@123";
    private static readonly IHashService HashService = new HashService();
    public UserFaker(Role role) : base("pt_BR")
    {

        RuleFor(u => u.Email, f => f.Internet.Email(provider: "gmail.com").ToLower());
        RuleFor(u => u.HashedPassword, f => HashService.HashPassword(DefaultTestPassword));
        RuleFor(u => u.IsActive, f => true);
        RuleFor(u => u.IsEmailVerified, f => true);
        RuleFor(u => u.CreatedAt, f => DateTime.UtcNow);
        RuleFor(u => u.UpdatedAt, f => DateTime.UtcNow);
        
        FinishWith((f,u) => u.SetRole(role));
    }
}