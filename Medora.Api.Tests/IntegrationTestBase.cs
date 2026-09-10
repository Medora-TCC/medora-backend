using Medora.Infrastructure.Data.EF;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected HttpClient Client { get; private set; } = null!;
    protected CustomWebAppFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Factory = new CustomWebAppFactory();
        await Factory.InitializeAsync();

        Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        using var scope = Factory.Services.CreateScope();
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
        await SeedAsync(db);

    }

    protected virtual Task SeedAsync(AppDbContext db) => Task.CompletedTask;
    protected virtual Task SeedEssentialsAsync(AppDbContext db) => Task.CompletedTask;

    /// <summary>
    /// Cria um novo scope + AppDbContext, para uso fora do InitializeAsync
    /// (ex: dentro do corpo de um [Fact] que precisa semear dados adicionais).
    /// Chamador é responsável por fazer dispose do scope retornado.
    /// </summary>
    protected IServiceScope CreateScope() => Factory.Services.CreateScope();

    protected AppDbContext CreateDbContext(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
    }
}