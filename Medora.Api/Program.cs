using System.Security.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Medora.Api.BackgroundJobs;
using Medora.Api.Configuration;
using Medora.Api.Hubs;
using Medora.Api.Middlewares;
using Medora.Application.Configuration;
using Medora.Application.Interfaces.Data;
using Medora.Infrastructure.Configuration;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Formatting.Json;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureHttpsDefaults(httpsOptions =>
    {
        httpsOptions.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
    });
});

builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration).Enrich.FromLogContext().WriteTo.Console(new JsonFormatter()));

builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

builder.Services.AddSignalR();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Politica", policy =>
    {
        policy.WithOrigins("https://localhost:7069", "http://localhost:5173", "http://localhost:5174", "http://localhost:8081")
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
            .WithHeaders("Content-Type", "Authorization", "X-Requested-With", "X-SignalR-User-Agent")
            .AllowCredentials()
            .SetPreflightMaxAge(TimeSpan.FromHours(1));
    });
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole("ADMIN"));
    
    options.AddPolicy("Doctor", policy => policy.RequireRole("DOCTOR"));
    
    options.AddPolicy("Patient", policy => policy.RequireRole("PATIENT"));

    options.AddPolicy("StandardAccess", policy =>
        policy.RequireAuthenticatedUser()
            .RequireAssertion(context => !context.User.HasClaim(c => c.Type == "MfaScope")));

    options.AddPolicy("MfaOnly", policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("MfaScope", "Intermediate"));
});

// Tentativas de codigo (MFA) por IP a cada 5 min. Em dev da para subir em RateLimits:MfaPerWindow.
var mfaPermitLimit = builder.Configuration.GetValue<int?>("RateLimits:MfaPerWindow") ?? 8;

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("Global", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ip,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 300,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 10
            }
        );
    });

    options.AddPolicy("Refresh", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ip,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(30),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 10
            });
    });

    options.AddPolicy("Login", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: ip,
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                SegmentsPerWindow = 3,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
    
    options.AddPolicy("Mfa", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: ip,
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = mfaPermitLimit,
                Window = TimeSpan.FromMinutes(5),
                SegmentsPerWindow = 3,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
    
    options.AddPolicy("ForgotPassword", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: ip,
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 8,
                Window = TimeSpan.FromMinutes(60),
                SegmentsPerWindow = 3,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });

    var prescriptionLookupLimit =
        builder.Configuration.GetValue<int?>(RateLimitPolicies.PrescriptionLookupLimitKey)
        ?? RateLimitPolicies.DefaultPrescriptionLookupLimit;

    options.AddPolicy(RateLimitPolicies.PrescriptionLookup, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: RateLimitPolicies.PrescriptionLookupPartitionKey(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = prescriptionLookupLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsync("Muitas requisições. Tente novamente mais tarde.", token);
    };
});

builder.Services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(365);
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHostedService<ConfirmationExpiryJob>();

var app = builder.Build();

await app.Services.GetRequiredService<IMessageTopologyService>().DeclareQueuesAsync(CancellationToken.None);

PublicBaseUrlPolicy.Enforce(
    app.Configuration,
    app.Environment,
    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Medora.Api.Arranque"));

// Atrás do ngrok todo mundo chegaria com o mesmo IP e dividiria o rate limit.
// Só proxies em loopback são aceitos, então quem acessa direto não forja o cabeçalho.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

app.UseSerilogRequestLogging();
app.UseMiddleware<AuditMiddleware>();
app.UseExceptionHandler();
app.UseHsts();
app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Medora Web API")
            .WithTheme(ScalarTheme.DeepSpace)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

var csp = app.Environment.IsDevelopment()
    ? "default-src 'self'; script-src 'self' 'unsafe-inline' 'unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; connect-src 'self' ws: wss: http: https:"
    : "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; connect-src 'self' ws: wss:; frame-ancestors 'none'";

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["Content-Security-Policy"] = csp;
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        context.Response.Headers["Permissions-Policy"] = "camera=(self), microphone=(self), geolocation=()";

        return Task.CompletedTask;
    });

    await next();
});

app.UseCors("Politica");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<TeleAppointmentHub>("/hubs/telemedicine");

app.Run();