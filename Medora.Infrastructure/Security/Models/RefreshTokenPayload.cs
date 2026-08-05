namespace Medora.Infrastructure.Security.Models;

internal record RefreshTokenPayload(string UserId, DateTime ExpiresAt);