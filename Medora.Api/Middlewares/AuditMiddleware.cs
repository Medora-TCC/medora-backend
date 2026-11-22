namespace Medora.Api.Middlewares;

using Medora.Api.Filters;
using Medora.Application.Interfaces.Services.Audit;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using System.Diagnostics;
using System.Security.Claims;

public class AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
{
    private static readonly string[] IgnoredPrefixes = ["/scalar", "/openapi", "/swagger", "/health"];

    public async Task InvokeAsync(HttpContext context, IAuditService auditService)
    {
        if (ShouldSkip(context))
        {
            await next(context);
            return;
        }

        var startedAt = Stopwatch.GetTimestamp();

        // a rota é lida antes: quando a requisição dá erro, o UseExceptionHandler limpa o endpoint e
        // a auditoria ficava "(sem rota)" e sem o processo (ex.: login com senha errada)
        var endpoint = context.GetEndpoint() as RouteEndpoint;

        try
        {
            await next(context);
        }
        finally
        {
            endpoint ??= context.GetEndpoint() as RouteEndpoint;
            var audit = endpoint?.Metadata.GetMetadata<AuditAttribute>();
            var entry = BuildEntry(context, endpoint, audit, Stopwatch.GetElapsedTime(startedAt));

            try
            {
                await auditService.RecordNowAsync(entry, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "Falha ao registrar auditoria de {Method} {Endpoint}", entry.HttpMethod, entry.Endpoint);
            }
        }
    }

    private static bool ShouldSkip(HttpContext context) =>
        HttpMethods.IsOptions(context.Request.Method) ||
        IgnoredPrefixes.Any(prefix => context.Request.Path.StartsWithSegments(prefix));

    private static AuditEntry BuildEntry(HttpContext context, RouteEndpoint? endpoint, AuditAttribute? audit, TimeSpan elapsed)
    {
        var statusCode = context.Response.StatusCode;
        var exception = context.Items[AuditItemKeys.Exception] as Exception;
        
        return new AuditEntry
        {
            OccurredAtUtc = DateTime.UtcNow,
            TraceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier,

            UserId = ResolveUserId(context),
            Role = context.User.FindFirstValue(ClaimTypes.Role),

            IpAddress = context.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Truncate(context.Request.Headers.UserAgent.ToString(), 512),

            HttpMethod = context.Request.Method,
            // sem rota (404 de caminho que não existe): guarda o caminho pedido, sem a query string
            Endpoint = endpoint?.RoutePattern.RawText ?? Truncate(context.Request.Path.Value, 256) ?? "(sem rota)",
            Process = audit?.Process,
            ResourceType = audit?.ResourceType,
            ResourceId = audit?.ResourceIdRouteKey is { } key ? context.GetRouteValue(key)?.ToString() : null,

            Result = ToResult(statusCode),
            StatusCode = statusCode,
            DurationMs = (long)elapsed.TotalMilliseconds,
            ExceptionType = exception?.GetType().Name,
            ErrorCode = context.Items[AuditItemKeys.ErrorCode] as string,
        };
    }

    private static AuditResult ToResult(int statusCode) => statusCode switch
    {
        StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden => AuditResult.Denied,
        >= 400 => AuditResult.Failure,
        _ => AuditResult.Success,
    };

    private static string? Truncate(string? value, int maxLength) =>
        string.IsNullOrEmpty(value) ? null : value.Length <= maxLength ? value : value[..maxLength];

    private static Guid? ResolveUserId(HttpContext context)
    {
        if (Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return userId;

        return context.Items.TryGetValue(AuditItemKeys.UserId, out var actor) && actor is Guid actorId
            ? actorId
            : null;
    }
}