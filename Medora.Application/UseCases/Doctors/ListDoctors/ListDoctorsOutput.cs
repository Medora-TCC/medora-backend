using Medora.Domain.Enums;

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
    bool HasPhoto,
    // muda quando o médico troca a foto (ms desde 1970); o app põe no endereço da foto (?v=)
    // para não mostrar a antiga do cache. Nulo sem foto
    long? PhotoVersion,
    // data da última confirmação do CRM/RQE no conselho (UTC); nula se nunca houve
    DateTime? VerificationDate,
    // selo calculado a partir da data acima; nulo se nunca houve verificação
    VerificationBadge? VerificationBadge);
