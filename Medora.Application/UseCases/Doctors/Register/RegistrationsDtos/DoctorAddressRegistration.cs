namespace Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;

public sealed record DoctorAddressRegistration
{
    public string? Street { get; init; }
    public string? Number { get; init; }
    public string? Neighborhood { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
    public string? Complement { get; init; }
}
