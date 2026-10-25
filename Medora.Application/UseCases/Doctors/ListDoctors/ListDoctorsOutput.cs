namespace Medora.Application.UseCases.Doctors.ListDoctors;

public record DoctorListItemOutput(
    Guid Id,
    string Name,
    IReadOnlyList<string> Specialties,
    string? City,
    string? State,
    bool InPerson,
    bool Online,
    double? DistanceMeters,
    // valor cobrado na teleconsulta (o do médico ou o padrão da plataforma); nulo se ele não atende online
    decimal? TeleconsultationPrice);
