using Bogus;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Models;
using Medora.Infrastructure.Security;
using System.Runtime.CompilerServices;

namespace Medora.Api.Tests.Fakers;

public class UserFaker : Faker<User>
{
    private const string DefaultTestPassword = "teste@123";
    private static readonly IHashService HashService = new HashService();
    internal static readonly ConditionalWeakTable<User, string> GeneratedNames = new();
    public UserFaker(Role role) : base("pt_BR")
    {

        string? pendingName = null;

        RuleFor(u => u.Email, f =>
        {
            var first = f.Name.FirstName();
            var last = f.Name.LastName();
            pendingName = $"{first} {last}";
            return f.Internet.Email(first, last, "gmail.com").ToLower();
        });
        RuleFor(u => u.HashedPassword, f => HashService.HashPassword(DefaultTestPassword));
        RuleFor(u => u.IsActive, f => true);
        RuleFor(u => u.IsEmailVerified, f => true);
        RuleFor(u => u.CreatedAt, f => DateTime.UtcNow);
        RuleFor(u => u.UpdatedAt, f => DateTime.UtcNow);
        
        FinishWith((f, u) =>
        {
            u.SetRole(role);
            if (pendingName is not null)
                GeneratedNames.AddOrUpdate(u, pendingName);
        });
    }
}