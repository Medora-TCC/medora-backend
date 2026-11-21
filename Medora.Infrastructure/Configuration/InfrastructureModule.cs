using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services;
using Medora.Application.Interfaces.Services.Audit;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Interfaces.Services.Documents;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.Interfaces.Services.Signatures;
using Medora.Application.Interfaces.Services.Signatures;
using Medora.Infrastructure.Audit;
using Medora.Infrastructure.Communication.Push;
using Medora.Infrastructure.Data.Dapper;
using Medora.Infrastructure.Data.Dapper.Queries;
using Medora.Infrastructure.Data.EF;
using Medora.Infrastructure.Data.EF.Repositories;
using Medora.Infrastructure.Documents;
using Medora.Infrastructure.ExternalApis;
using Medora.Infrastructure.ExternalApis.Documenso;
using Medora.Infrastructure.ExternalApis.Payments;
using Medora.Infrastructure.Logger;
using Medora.Infrastructure.Security;
using Medora.Infrastructure.Signatures;
using Medora.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using RabbitMQ.Client;
using StackExchange.Redis;

namespace Medora.Infrastructure.Configuration;

public static class InfrastructureModule
{
    public static void AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPaymentGateway(configuration);
        services.AddContext(configuration);
        services.AddDapper(configuration);
        services.AddMinio(configuration);
        services.AddRedis(configuration);
        services.AddRabbitMQ(configuration);
        services.AddMapbox(configuration);
        services.AddDocumenso(configuration);
        services.ConfigureVerificationApiHttpClient(configuration);

        services.AddHttpClient<IPushNotificationSender, ExpoPushClient>(client =>
            ExpoPushClient.ConfigureClient(client, configuration["Push:ExpoAccessToken"]));

        services.AddSingleton<ISignedPdfInspector, SignedPdfInspector>();
        services.AddSingleton<IClinicalPdfGenerator, ClinicalPdfGenerator>();
        services.AddSingleton<ISecretCodeGenerator, SecretCodeGenerator>();

        services.AddSingleton<IScopedSignatureCollector, ScopedSignatureCollector>();

        // Queries, repositórios, serviços e publishers entram pela interface Medora que implementam
        services.Scan(scan => scan
            .FromAssemblies(typeof(InfrastructureModule).Assembly)
            .AddClasses(classes => classes.Where(type =>
                // Typed client com pipeline de resiliência: registrado em ConfigureVerificationApiHttpClient.
                // Se o Scan o registrasse de novo, ele ganharia (último registro vence) e receberia um HttpClient
                // padrão, com Timeout de 100 s e sem Polly.
                type != typeof(CouncilValidationService)
                && (type.Name.EndsWith("Queries")
                    || type.Name.EndsWith("Repository")
                    || type.Name.EndsWith("Service")
                    || type.Name.EndsWith("Publisher"))))
            .AsImplementedInterfaces(@interface => @interface.Namespace?.StartsWith("Medora") == true)
            .WithScopedLifetime());

        //services.AddHttpClient<ICouncilValidationService, CouncilValidationService>();
        services.AddScoped<IProfessionalRegistrationQueries, ProfessionalRegistrationQueries>();
        services.AddScoped<IPersonQueries, PersonQueries>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IRqesDoctorsQueries, RqesDoctorsQuery>();
        
        services.AddScoped<IWorkerEventLogger, WorkerEventLogger>();

        services.AddSingleton<IMessageTopologyService, MessageTopologyService>();
        services.AddSingleton<AuditQueue>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddHostedService<AuditBackgroundWorker>();
        services.AddHostedService<AuditRetentionWorker>();
        services.AddScoped<ISessionRevocationStore, RedisSessionRevocationStore>();
        services.AddSingleton<AuditQueue>();
        services.AddHostedService<AuditBackgroundWorker>();
        services.TryAddScoped<IAuditActorContext, NoOpAuditActorContext>();
    }

    private static void AddPaymentGateway(this IServiceCollection services, IConfiguration configuration)
    {
        var type = configuration["PaymentGateway:Type"] ?? "Fake";

        if (type.Equals("MercadoPago", StringComparison.OrdinalIgnoreCase))
        {
            var options = configuration.GetSection(MercadoPagoOptions.SectionName).Get<MercadoPagoOptions>()
                          ?? new MercadoPagoOptions();

            services.AddSingleton(options);
            services.AddHttpClient<IPaymentGateway, MercadoPagoGateway>(client =>
                MercadoPagoGateway.ConfigureClient(client, options));
            return;
        }

        services.AddSingleton<IPaymentGateway>(_ => new FakePaymentGateway(
            configuration["PaymentGateway:Scenario"] ?? "success"));
    }

    private static void AddContext(this IServiceCollection services, IConfiguration configuration)
    {
        var pgMasterConnectionString = configuration.GetConnectionString("PostgresMasterConnection")
            ?? throw new InvalidOperationException("String de  principal PostgreSQL não encontrada.");

        services.AddHttpContextAccessor();
        services.AddScoped<AuditTrailInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            options.UseNpgsql(pgMasterConnectionString,
                    b => b
                        .UseNetTopologySuite()
                        .MigrationsAssembly("Medora.Infrastructure"))
                .AddInterceptors(serviceProvider.GetRequiredService<AuditTrailInterceptor>()));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
    }

    private static void AddDapper(this IServiceCollection services, IConfiguration configuration)
    {
        var pgReadOnlyConnectionString = configuration.GetConnectionString("PostgresReadOnlyConnection")
                                         ?? throw new InvalidOperationException(
                                             "String de  principal PostgreSQL não encontrada.");

        services.AddTransient<ISqlConnectionFactory>(_ => new PgSqlConnectionFactory(pgReadOnlyConnectionString));
    }

    private static void AddMinio(this IServiceCollection services, IConfiguration configuration)
    {
        var minioUser = configuration["Minio:User"]
                        ?? throw new InvalidOperationException("Usuário minio não encontrado.");

        var minioPassword = configuration["Minio:Password"]
                            ?? throw new InvalidOperationException("Senha minio não encontrado.");

        var minioUrl = configuration["Minio:Url"]
                       ?? throw new InvalidOperationException("Url minio não encontrado.");

        var credentials = new BasicAWSCredentials(minioUser, minioPassword);

        var config = new AmazonS3Config
        {
            ServiceURL = minioUrl,
            ForcePathStyle = true,
        };

        services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(credentials, config));

        services.AddHostedService<ClinicalBucketInitializer>();
    }

    private static void AddRedis(this IServiceCollection services, IConfiguration configuration)
    {
        var redisConnection = configuration.GetConnectionString("RedisConnection")
                              ?? throw new InvalidOperationException("String de conexão Redis não encontrada.");

        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnection));
    }

    private static void AddRabbitMQ(this IServiceCollection services, IConfiguration configuration)
    {
        var rabbitHost = configuration["RabbitMQ:HostName"]
                         ?? throw new InvalidOperationException("Hostname RabbitMQ não encontrado.");
        var rabbitPort = configuration["RabbitMQ:Port"]
                         ?? throw new InvalidOperationException("Porta RabbitMQ não encontrado.");
        var rabbitUser = configuration["RabbitMQ:UserName"]
                         ?? throw new InvalidOperationException("Usuário RabbitMQ não encontrado.");
        var rabbitPassword = configuration["RabbitMQ:Password"]
                             ?? throw new InvalidOperationException("Senha RabbitMQ não encontrada.");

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
    }

    private static void AddMapbox(this IServiceCollection services, IConfiguration configuration)
    {
        var baseUrl = configuration["Mapbox:BaseUrl"] ?? "https://api.mapbox.com/";
        var timeoutValue = configuration["Mapbox:TimeoutSeconds"] ?? "10";

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var mapboxUri))
            throw new InvalidOperationException("URL base do Mapbox inválida.");

        if (!int.TryParse(timeoutValue, out var timeoutSeconds) || timeoutSeconds <= 0)
            throw new InvalidOperationException("Timeout do Mapbox inválido.");

        services.AddHttpClient("MapboxGeocoding", client =>
        {
            client.BaseAddress = mapboxUri;
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
    }

    private static void AddDocumenso(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DocumensoOptions>(configuration.GetSection(DocumensoOptions.SectionName));

        services.AddSingleton<DocumensoCircuitState>();
        services.AddSingleton<ISignatureServiceHealth>(sp => sp.GetRequiredService<DocumensoCircuitState>());

        services.AddHttpClient<IDocumensoClient, DocumensoClient>((sp, http) =>
            {
                var options = sp.GetRequiredService<IOptions<DocumensoOptions>>().Value;
                http.BaseAddress = new Uri(options.BaseUrl);
                http.Timeout = TimeSpan.FromSeconds(30);
            })
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
            .AddResilienceHandler("documenso", (pipeline, context) =>
            {
                var circuit = context.ServiceProvider.GetRequiredService<DocumensoCircuitState>();

                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    ShouldHandle = args =>
                    {
                        var isGet = args.Context.GetRequestMessage()?.Method == HttpMethod.Get;
                        return new ValueTask<bool>(isGet && HttpClientResiliencePredicates.IsTransient(args.Outcome));
                    },
                    MaxRetryAttempts = 3,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    Delay = TimeSpan.FromSeconds(2)
                });

                pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = 0.5,
                    SamplingDuration = TimeSpan.FromSeconds(60),
                    MinimumThroughput = 4,
                    BreakDuration = TimeSpan.FromSeconds(30),
                    OnOpened = _ =>
                    {
                        circuit.Set(SignatureServiceState.Unavailable);
                        return default;
                    },
                    OnHalfOpened = _ =>
                    {
                        circuit.Set(SignatureServiceState.Degraded);
                        return default;
                    },
                    OnClosed = _ =>
                    {
                        circuit.Set(SignatureServiceState.Healthy);
                        return default;
                    }
                });

                pipeline.AddTimeout(TimeSpan.FromSeconds(20));
            });

        services.AddScoped<ISignatureProvider, DocumensoSignatureProvider>();
    }

    // A consulta ao conselho (InfoSimples) leva de 1 a 5 min.
    private const int DefaultAttemptTimeoutSeconds = 360; // 6 min por tentativa
    private const int DefaultTotalTimeoutSeconds = 480;   // 8 min no total; deve ficar abaixo do StaleAfter (10 min) do reconciliador

    private static void ConfigureVerificationApiHttpClient(this IServiceCollection services,
        IConfiguration configuration)
    {
        var attemptTimeout = TimeSpan.FromSeconds(
            configuration.GetValue("InfoSimples:AttemptTimeoutSeconds", DefaultAttemptTimeoutSeconds));
        var totalTimeout = TimeSpan.FromSeconds(
            configuration.GetValue("InfoSimples:TotalTimeoutSeconds", DefaultTotalTimeoutSeconds));

        if (attemptTimeout <= TimeSpan.Zero || totalTimeout <= attemptTimeout)
            throw new InvalidOperationException(
                "InfoSimples: AttemptTimeoutSeconds deve ser > 0 e TotalTimeoutSeconds deve ser maior que ele.");

        services.AddHttpClient<ICouncilValidationService, CouncilValidationService>(client =>
            {
                // Quem limita o tempo é o pipeline do Polly abaixo.
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .AddResilienceHandler("infosimples", builder =>
            {
                builder.AddTimeout(new HttpTimeoutStrategyOptions
                {
                    Name = "infosimples-total-timeout",
                    Timeout = totalTimeout
                });

                builder.AddRetry(new HttpRetryStrategyOptions
                {
                    Name = "infosimples-retry",
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromSeconds(2),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    ShouldRetryAfterHeader = true,
                    // Retenta falha rápida (5xx, 408, 429, rede), mas NÃO estouro de timeout: cada tentativa
                    // lenta pode levar 6 min numa API paga, e o reagendamento gravado no banco já cobre esse caso.
                    ShouldHandle = args => ValueTask.FromResult(
                        args.Outcome.Exception is HttpRequestException ||
                        args.Outcome.Result is { StatusCode: >= HttpStatusCode.InternalServerError
                                                   or HttpStatusCode.RequestTimeout
                                                   or HttpStatusCode.TooManyRequests })
                });

                builder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    Name = "infosimples-circuit-breaker",
                    FailureRatio = 0.5,
                    MinimumThroughput = 3,
                    SamplingDuration = TimeSpan.FromSeconds(30),
                    BreakDuration = TimeSpan.FromSeconds(30)
                });

                builder.AddTimeout(new HttpTimeoutStrategyOptions
                {
                    Name = "infosimples-attempt-timeout",
                    Timeout = attemptTimeout
                });
            });
    }
}