using Medora.Api.Tests.Seeding;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit.Abstractions;

namespace Medora.Api.Tests.Seeding;

/// <summary>
/// NÃO é um teste de verificação. É um gatilho manual para popular
/// o banco de desenvolvimento com dados via Bogus (Essentials + Master).
///
/// Por padrão, este teste é um NO-OP e passa instantaneamente — ele só
/// executa a seed de verdade quando a variável de ambiente RUN_SEED=true
/// está definida. Isso permite rodar `dotnet test` normalmente, sempre,
/// sem precisar excluir categoria nem mudar nenhum comando existente.
///
/// Para popular o banco:
///     RUN_SEED=true dotnet test --filter "FullyQualifiedName~DatabaseSeeder"
///
/// No PowerShell:
///     $env:RUN_SEED="true"; dotnet test --filter "FullyQualifiedName~DatabaseSeeder"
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
        if (!IsSeedEnabled())
        {
            _output.WriteLine("Seeding not enabled");
            return;
        }
        
        var connectionString = LoadConnectionString();
        _output.WriteLine($"Connected in: {connectionString}");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, x => x.UseNetTopologySuite())
            .Options;
        
        await using var db =  new AppDbContext(options);

        //todo aplicar migrations?
        _output.WriteLine($"Seeding (Essentials + Master): {db.Database}");
        await SeedData.SeedMasterAsync(db);

        _output.WriteLine("Banco de desenvolvimento populado com sucesso (Essentials + Master).");
    }

    private static bool IsSeedEnabled()
        => Environment.GetEnvironmentVariable("RUN_SEED")
        ?.Equals("true", StringComparison.OrdinalIgnoreCase) ?? false;
    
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