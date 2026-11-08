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
    decimal? TeleconsultationPrice,
    // média das avaliações (1 a 5, uma casa decimal); nula se o médico ainda não foi avaliado
    decimal? RatingAverage,
    long RatingCount,
    // se tem foto em GET /api/v1/Doctor/{id}/photo
    bool HasPhoto);
