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
using RabbitMQ.Client;
using StackExchange.Redis;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

public class CustomWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgis/postgis:16-3.4-alpine")
    .WithDatabase("medora_test")
    .WithUsername("test")
    .WithPassword("test")
    .Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();
    private readonly RabbitMqContainer _rabbitmq = new RabbitMqBuilder("rabbitmq:3-management-alpine").Build();

    private string _connectionString = null!;
    private string _redisConnectionString = null!;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync(), _rabbitmq.StartAsync());
        _connectionString = _postgres.GetConnectionString();
        _redisConnectionString = _redis.GetConnectionString();
    }

    public new async Task DisposeAsync()
    {
        // Dispose remove o container; só Stop deixava um container parado por classe de teste
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
        await _rabbitmq.DisposeAsync();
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

                ["Signatures:PublicBaseUrl"] = "https://localhost:5001",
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

            Remove<IConnectionMultiplexer>(services);
            services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(_redisConnectionString));

            Remove<IConnection>(services);
            services.AddSingleton<IConnection>(_ =>
            {
                var factory = new ConnectionFactory { Uri = new Uri(_rabbitmq.GetConnectionString()) };
                return factory.CreateConnectionAsync().GetAwaiter().GetResult();
            });
        });
    }

    private static void Remove<T>(IServiceCollection services)
    {
        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(T));
        if (descriptor is not null)
            services.Remove(descriptor);
    }
}