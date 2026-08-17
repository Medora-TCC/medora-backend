using Medora.Api.Tests.Infrastructure.Data;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;

namespace Medora.Api.Tests;

public static class SeedData
{
    
    /// <summary>
    /// Apenas tabelas de configuração/domínio fixo (specialties, appointment types, etc.)
    /// Uso: subir a API rapidamente com o mínimo necessário pra não quebrar FKs.
    /// </summary>
    public static async Task SeedEssentialsAsync(AppDbContext db)
    {
        await SeedSpecialtiesAsync(db);
        //await SeedRolesAsync(db);
        
        await db.SaveChangesAsync();
    }
    
    /// <summary>
    /// Essentials + dados fake completos (médicos, pacientes, consultas).
    /// Uso: desenvolvimento local, testes de validação da consulta.
    /// </summary>
    public static async Task SeedMasterAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.Roles.AnyAsync())
        {
            Console.WriteLine("teste");
        }
        else
        {
            Console.WriteLine("teste");
        }
        
    }
    
    public static async Task SeedBaseAsync(AppDbContext db)
    {
        await SeedSpecialtiesAsync(db);
        await SeedRolesAsync(db);
        await db.SaveChangesAsync();
    }
    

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


        var specialtiesToAdd = TestSpecialties.All
            .Where(s => !existing.Contains(s.Name))
            .ToList();
        
        if(specialtiesToAdd.Count == 0)
            return;
        
        await db.Specialties.AddRangeAsync(specialtiesToAdd);
        await db.SaveChangesAsync();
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