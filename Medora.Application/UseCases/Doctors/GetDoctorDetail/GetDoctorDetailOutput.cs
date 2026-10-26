namespace Medora.Application.UseCases.Doctors.GetDoctorDetail;

public record DoctorAddressOutput(
    string Street,
    string Number,
    string Neighborhood,
    string City,
    string State,
    string PostalCode,
    string? Complement);

public record GetDoctorDetailOutput(
    Guid Id,
    string Name,
    IReadOnlyList<string> Specialties,
    DoctorAddressOutput? Address,
    bool InPerson,
    bool Online,
    long TotalConsultations,
    // valor cobrado na teleconsulta (o do médico ou o padrão da plataforma); nulo se ele não atende online
    decimal? TeleconsultationPrice);
