using DotNet.Testcontainers.Builders;
using Medora.Api.Tests.Infrastrucutre;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Infrastructure.Data.Dapper;
using Medora.Infrastructure.Data.EF;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using RabbitMQ.Client;
using StackExchange.Redis;
using Testcontainers.PostgreSql;

public class CustomWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
    .WithImage("postgres:16-alpine")
    .WithDatabase("medora_test")
    .WithUsername("test")
    .WithPassword("test")
    .Build();

    private string _connectionString = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _connectionString = _postgres.GetConnectionString();
    }

    public new async Task DisposeAsync()
    {
        await _postgres.StopAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Jwt:Key"] = "MedoraTestSecretKeyComPeloMenos32Bytes!",
                ["Jwt:Issuer"] = "MedoraTest",
                ["Jwt:Audience"] = "MedoraTestAudience",

                ["ConnectionStrings:PostgresMasterConnection"] = _connectionString,
                ["ConnectionStrings:PostgresReadOnlyConnection"] = _connectionString,

                ["ConnectionStrings:MongoConnection"] = "mongodb://localhost:27017",
                ["ConnectionStrings:RedisConnection"] = "localhost:6379",
                ["RabbitMQ:HostName"] = "localhost",
                ["RabbitMQ:Port"] = "5672",
                ["RabbitMQ:UserName"] = "guest",
                ["RabbitMQ:Password"] = "guest",
            }!);
        });

        builder.ConfigureServices(services =>
        {
            Remove<DbContextOptions<AppDbContext>>(services);

            var dbContextDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(AppDbContext));
            if (dbContextDescriptor is not null)
                services.Remove(dbContextDescriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_connectionString));

            Remove<ISqlConnectionFactory>(services);
            services.AddTransient<ISqlConnectionFactory>(_ =>
                new PgSqlConnectionFactory(_connectionString));

            Remove<IMongoClient>(services);
            services.AddSingleton<IMongoClient>(_ => new NoOpMongoClient());

            Remove<IConnectionMultiplexer>(services);
            services.AddSingleton<IConnectionMultiplexer>(_ => NoOpRedis.Instance);

            Remove<IConnection>(services);
            services.AddSingleton<IConnection>(_ => new NoOpRabbitConnection());
        });
    }

    private static void Remove<T>(IServiceCollection services)
    {
        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(T));
        if (descriptor is not null)
            services.Remove(descriptor);
    }
}