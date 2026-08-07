namespace Medora.Infrastructure.Security.Models;

public record TrustedDeviceTokenPayload(string UserAgent, string IpAddress);