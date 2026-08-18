using Medora.Api.Tests.Seeding;
using Medora.Infrastructure.Data.EF;

namespace Medora.Api.Tests.Controllers;

/// <summary>
/// Gatilho manual para popular o banco de desenvolvimento (o mesmo
/// banco Postgres usado nos testes de integração) com dados completos
/// via Bogus — médicos, pacientes, consultas. Não roda no CI normal.
/// Executar: dotnet test --filter "FullyQualifiedName~SeedRunnerTests"
/// </summary>
public class SeedRunnerController : IntegrationTestBase
{
    protected override Task SeedEssentialsAsync(AppDbContext db)
        => SeedData.SeedEssentialsAsync(db);
    
    [Fact]
    [Trait("Category", "ManualSeed")]
    public async Task GenerateDevDatabase()
    {
        using var scope = CreateScope();
        var db = CreateDbContext(scope);

        await SeedData.SeedMasterAsync(db);

        Console.WriteLine("Banco de desenvolvimento populado com sucesso (Essentials + Master).");
    }
}