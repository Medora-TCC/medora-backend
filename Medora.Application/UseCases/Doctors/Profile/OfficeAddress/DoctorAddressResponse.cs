namespace Medora.Application.UseCases.Doctors.Profile.OfficeAddress;

// Located indica se o endereço tem coordenadas, ou seja, se o médico aparece na busca por distância
public record DoctorAddressResponse(
    string Street,
    string Number,
    string Neighborhood,
    string City,
    string State,
    string PostalCode,
    string? Complement,
    bool Located)
{
    public static DoctorAddressResponse From(Domain.Models.Address address) => new(
        address.Street!,
        address.Number!,
        address.Neighborhood!,
        address.City!,
        address.State!,
        address.PostalCode!,
        string.IsNullOrEmpty(address.Complement) ? null : address.Complement,
        address.Location is not null);
}
