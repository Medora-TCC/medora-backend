using Medora.Infrastructure.Data.EF;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Api.Tests;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected HttpClient Client { get; private set; } = null!;
    private CustomWebAppFactory _factory = null!;

    public async Task InitializeAsync()
    {
        _factory = new CustomWebAppFactory();
        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.EnsureCreatedAsync();
        await SeedAsync(db);
    }

    protected virtual Task SeedAsync(AppDbContext db) => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await _factory.DisposeAsync();
    }
}