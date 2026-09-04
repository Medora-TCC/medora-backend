using Medora.Infrastructure.Data.EF;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected HttpClient Client { get; private set; } = null!;
    private CustomWebAppFactory _factory = null!;

    public async Task InitializeAsync()
    {
        _factory = new CustomWebAppFactory();
        await _factory.InitializeAsync();

        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var retries = 5;
        while (retries > 0)
        {
            try
            {
                await db.Database.MigrateAsync();
                break;
            }
            catch (NpgsqlException)
            {
                retries--;
                if (retries == 0) throw;
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        await SeedEssentialsAsync(db);
        //await SeedAsync(db);

    }

    protected virtual Task SeedAsync(AppDbContext db) => Task.CompletedTask;
    protected virtual Task SeedEssentialsAsync(AppDbContext db) => Task.CompletedTask;

    /// <summary>
    /// Cria um novo scope + AppDbContext, para uso fora do InitializeAsync
    /// (ex: dentro do corpo de um [Fact] que precisa semear dados adicionais).
    /// Chamador é responsável por fazer dispose do scope retornado.
    /// </summary>
    protected IServiceScope CreateScope() => _factory.Services.CreateScope();

    protected AppDbContext CreateDbContext(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    public async Task DisposeAsync()
    {
        Client.Dispose();
        await _factory.DisposeAsync();
    }
}