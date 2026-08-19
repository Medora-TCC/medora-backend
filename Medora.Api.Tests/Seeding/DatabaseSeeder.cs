using Medora.Api.Tests.Seeding;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit.Abstractions;

namespace Medora.Api.Tests.Seeding;

/// <summary>
/// NÃO é um teste de verificação. É um gatilho manual para preencher
/// o banco de desenvolvimento com dados via Bogus (Essentials + Master).
///
/// NUNCA roda junto com a suite normal — está marcado com Category=ManualSeed
/// e deve ser executado isoladamente:
///
///     dotnet test --filter "FullyQualifiedName~DatabaseSeeder"
///
/// A suite normal de integração (Testcontainers) deve sempre excluir isso:
///
///     dotnet test --filter "Category!=ManualSeed"
/// </summary>
///

[Trait("Category", "ManualSeed")]
public class DatabaseSeeder
{
    private readonly ITestOutputHelper _output;
    public DatabaseSeeder(ITestOutputHelper output)
        => _output = output;
    
    [Fact]
    [Trait("Category", "ManualSeed")]
    public async Task Run_FillDatabaseWithMasterData()
    {
        var connectionString = LoadConnectionString();
        _output.WriteLine($"Connected in: {connectionString}");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        
        await using var db =  new AppDbContext(options);

        //todo aplicar migrations?
        _output.WriteLine($"Seeding (Essentials + Master): {db.Database}");
        await SeedData.SeedMasterAsync(db);

        _output.WriteLine("Banco de desenvolvimento populado com sucesso (Essentials + Master).");
    }

    private static string LoadConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddEnvironmentVariables()
            .Build();

        
        return configuration.GetConnectionString("PostgresMasterConnection")
               ?? throw new InvalidOperationException(
                   "ConnectionStrings:PostgresMasterConnection not configured in appsettings.json.");
    }
}