using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Medora.Api.Tests.Integration;

/// <summary>
/// Banco próprio dos testes de integração, com as migrations e o compose/seed-dev.sql aplicados.
/// Antes eles rodavam no banco de desenvolvimento (porta 10007) e apagavam as consultas da dra.teste.
/// </summary>
public class SeedDevDatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgis/postgis:16-3.4-alpine")
        .WithDatabase("medora")
        .WithUsername("admin")
        .WithPassword("admin_pwd")
        .Build();

    public string ConnectionString { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        ConnectionString = $"{_postgres.GetConnectionString()};Pooling=false";

        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, b => b.UseNetTopologySuite())
            .Options);

        await db.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS postgis;");
        await db.Database.MigrateAsync();

        var seed = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Integration", "seed-dev.sql"));
        await db.Database.ExecuteSqlRawAsync(seed);
    }

    public async Task DisposeAsync() => await _postgres.DisposeAsync();
}
