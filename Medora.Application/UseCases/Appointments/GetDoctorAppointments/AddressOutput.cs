using Medora.Domain.Models;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public record AddressOutput(
    string? Street,
    string? Number,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State,
    string? PostalCode
)
{
    public static AddressOutput From(Address address) => new(
        address.Street,
        address.Number,
        address.Complement,
        address.Neighborhood,
        address.City,
        address.State,
        address.PostalCode
    );
}