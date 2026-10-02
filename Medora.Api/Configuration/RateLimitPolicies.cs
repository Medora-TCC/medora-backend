namespace Medora.Api.Configuration;

public static class RateLimitPolicies
{
    public const string PrescriptionLookup = "prescription-lookup";

    public const string PrescriptionLookupLimitKey = "RateLimits:PrescriptionLookupPerMinute";

    public const int DefaultPrescriptionLookupLimit = 10;

    public const string PublicIdRouteKey = "publicId";

    public static string PrescriptionLookupPartitionKey(HttpContext httpContext)
    {
        var origin = httpContext.Connection.RemoteIpAddress?.ToString() ?? "no-origin";

        var routed = httpContext.Request.RouteValues.TryGetValue(PublicIdRouteKey, out var value)
            ? value?.ToString()
            : null;

        var prescription = Guid.TryParse(routed, out var publicId)
            ? publicId.ToString("D")
            : $"no-prescription:{httpContext.Request.Path.Value?.ToLowerInvariant()}";

        return $"{origin}|{prescription}";
    }
}
