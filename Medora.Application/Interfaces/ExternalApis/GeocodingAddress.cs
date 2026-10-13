namespace Medora.Application.Interfaces.ExternalApis;

public sealed record GeocodingAddress(
    string Street,
    string Number,
    string Neighborhood,
    string City,
    string State,
    string PostalCode,
    string? Complement);
