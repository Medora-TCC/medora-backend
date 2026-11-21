namespace Medora.Application.UseCases.Doctors.Profile.OfficeAddress;

public record DoctorAddressRequest(
    string Street,
    string Number,
    string Neighborhood,
    string City,
    string State,
    string PostalCode,
    string? Complement);
