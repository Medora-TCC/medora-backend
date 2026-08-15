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

        await SeedAsync(db);
    }

    protected virtual Task SeedAsync(AppDbContext db) => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await _factory.DisposeAsync();
    }
}