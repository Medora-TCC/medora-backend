using Medora.Api.Tests.Infrastrucutre;
using Medora.Infrastructure.Data.EF;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using RabbitMQ.Client;
using StackExchange.Redis;

namespace Medora.Api.Tests;

public class CustomWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"MedoraTestDb-{Guid.NewGuid()}";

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

                ["ConnectionStrings:PostgresMasterConnection"] = "Host=localhost;Database=fake",
                ["ConnectionStrings:PostgresReadOnlyConnection"] = "Host=localhost;Database=fake",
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
            var descriptor = services.SingleOrDefault(
       d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            var dbContextDescriptor = services.SingleOrDefault(
        d => d.ServiceType == typeof(AppDbContext));
            if (dbContextDescriptor is not null)
                services.Remove(dbContextDescriptor);


            var efServiceDescriptors = services
            .Where(d => d.ServiceType.FullName?
            .StartsWith("Microsoft.EntityFrameworkCore") == true)
            .ToList();
            foreach (var d in efServiceDescriptors)
                services.Remove(d);

            Remove<DbContextOptions<AppDbContext>>(services);
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));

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