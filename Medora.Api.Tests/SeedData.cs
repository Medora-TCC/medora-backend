using Medora.Infrastructure.Data.EF;

namespace Medora.Api.Tests;

public static class SeedData
{
    // Seed mínimo — cada classe de teste adiciona o que precisar via SeedAsync
    public static async Task SeedBaseAsync(AppDbContext db)
    {
        // roles, specialties, etc — entidades que quase todos os testes precisam
        await db.SaveChangesAsync();
    }
}