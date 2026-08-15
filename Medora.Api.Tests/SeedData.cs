using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;

namespace Medora.Api.Tests;

public static class SeedData
{
    public static async Task SeedBaseAsync(AppDbContext db)
    {
        await SeedSpecialtiesAsync(db);
        await SeedRolesAsync(db);
        await db.SaveChangesAsync();
    }

    private static readonly string[] SpecialtyNames =
{
    "ALERGISTA E IMUNOLOGISTA",
    "ANESTESIOLOGISTA",
    "CARDIOLOGISTA",
    "CIRURGIÃO GERAL",
    "CIRURGIÃO PEDIÁTRICO",
    "CIRURGIÃO PLÁSTICO",
    "CIRURGIÃO VASCULAR",
    "CLÍNICO GERAL",
    "DERMATOLOGISTA",
    "ENDOCRINOLOGISTA",
    "GASTROENTEROLOGISTA",
    "GERIATRA",
    "GINECOLOGISTA E OBSTETRA",
    "INFECTOLOGISTA",
    "MEDICO EMERGENCISTA",
    "MEDICO DE FAMÍLIA",
    "MEDICO DO TRABALHO",
    "INTENSIVISTA",
    "NEFROLOGISTA",
    "NEUROLOGISTA",
    "NUTRÓLOGO",
    "OFTALMOLOGISTA",
    "ONCOLOGISTA CLÍNICO",
    "ORTOPEDISTA E TRAUMATOLOGISTA",
    "OTORRINOLARINGOLOGISTA",
    "PEDIATRA",
    "PNEUMOLOGISTA",
    "PSIQUIATRA",
    "RADIOLOGISTA",
    "REUMATOLOGISTA",
    "UROLOGISTA",
};

    private static readonly string[] Roles =
    {
        "DOUTOR",
        "ADMIN",
        "PACIENTE"
    };

    private static async Task SeedSpecialtiesAsync(AppDbContext db)
    {
        var existing = (await db.Specialties
                .Select(s => s.Name)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var name in SpecialtyNames)
        {
            if (existing.Contains(name))
                continue;

            var specialty = new Specialty();
            specialty.SetName(name);

            await db.Specialties.AddAsync(specialty);
        }
    }

    private static async Task SeedRolesAsync(AppDbContext db)
    {
        var existing = (await db.Roles
            .Select(r => r.Name)
            .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var name in Roles)
        {
            if (existing.Contains(name))
                continue;

            var role = new Role();
            role.SetRoleName(name);

            await db.Roles.AddAsync(role);
        }
    }
}