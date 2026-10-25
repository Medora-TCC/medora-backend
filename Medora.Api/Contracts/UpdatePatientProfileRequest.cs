namespace Medora.Api.Contracts;

public record UpdatePatientProfileRequest(string FullName, string? SocialName, string Phone, string? Phone2);
