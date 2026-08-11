using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Interfaces.Services.Security;
using Medora.Infrastructure.Communication;
using Medora.Infrastructure.Communication.Email;
using Medora.Infrastructure.Data;
using Medora.Infrastructure.Data.Dapper;
using Medora.Infrastructure.Data.Dapper.Queries;
using Medora.Infrastructure.Data.EF;
using Medora.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using RabbitMQ.Client;
using StackExchange.Redis;

namespace Medora.Infrastructure.Configuration;

public static class InfrastructureModule
{
    public static void AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var pgMasterConnectionString = configuration.GetConnectionString("PostgresMasterConnection") ??
                                       throw new InvalidOperationException(
                                           "String de  principal PostgreSQL não encontrada.");
        var pgReadOnlyConnectionString = configuration.GetConnectionString("PostgresReadOnlyConnection") ??
                                         throw new InvalidOperationException(
                                             "String de  principal PostgreSQL não encontrada.");
        var mongoConnection = configuration.GetConnectionString("MongoConnection") ??
                              throw new InvalidOperationException("String de conexão MongoDB não encontrada.");
        var redisConnection = configuration.GetConnectionString("RedisConnection") ??
                              throw new InvalidOperationException("String de conexão Redis não encontrada.");
        var rabbitHost = configuration["RabbitMQ:HostName"] ??
                         throw new InvalidOperationException("Hostname RabbitMQ não encontrado.");
        var rabbitPort = configuration["RabbitMQ:Port"] ??
                         throw new InvalidOperationException("Porta RabbitMQ não encontrado.");
        var rabbitUser = configuration["RabbitMQ:UserName"] ??
                         throw new InvalidOperationException("Usuário RabbitMQ não encontrado.");
        var rabbitPassword = configuration["RabbitMQ:Password"] ??
                             throw new InvalidOperationException("Senha RabbitMQ não encontrada.");

        // EFCore
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(pgMasterConnectionString,
                b => b.MigrationsAssembly("Medora.Infrastructure")));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());

        // Dapper
        services.AddTransient<ISqlConnectionFactory>(_ => new PgSqlConnectionFactory(pgReadOnlyConnectionString));

        // Queries
        services.AddScoped<IUserQueries, UserQueries>();

        // MongoDB
        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnection));

        // Redis
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnection));
        services.AddScoped<IRedisService, RedisService>();

        // RabbitMQ
        services.AddSingleton<IConnection>(_ =>
        {
            var factory = new ConnectionFactory
            {
                HostName = rabbitHost,
                Port = int.Parse(rabbitPort),
                UserName = rabbitUser,
                Password = rabbitPassword
            };
            return factory.CreateConnectionAsync().GetAwaiter().GetResult();
        });

        // Services
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IHashService, HashService>();
        services.AddScoped<ITrustedDeviceService, TrustedDeviceService>();
        services.AddScoped<IOtpService, OtpNetService>();

        services.AddScoped<IEmailService, MailPitEmailService>();

        // Publisher
        services.AddScoped<IMessageBus, RabbitMqPublisher>();
    }
}