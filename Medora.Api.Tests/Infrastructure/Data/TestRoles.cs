using Medora.Domain.Models;

namespace Medora.Api.Tests.Infrastructure.Data;

public static class TestRoles
{
    private static readonly DateTime FixedDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly Role Admin = CreateRole("ADMIN", FixedDate);
    private static readonly Role Doctor = CreateRole("DOCTOR", FixedDate);
    private static readonly Role Patient = CreateRole("PATIENT", FixedDate);

    public static readonly List<Role> AllRoles = [Admin, Doctor, Patient];
    
    private static Role CreateRole(string name, DateTime time)
    {
        var role = new Role
        {
            CreatedAt = time,
            UpdatedAt = time
        };
        
        role.SetRoleName(name);
        
        return role;
    }
        
}