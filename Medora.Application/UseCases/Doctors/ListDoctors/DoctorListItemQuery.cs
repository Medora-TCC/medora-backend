namespace Medora.Application.UseCases.Doctors.ListDoctors;

public record DoctorListItemQuery(
    Guid DoctorId,
    string DoctorName,
    string? Specialties,
    string? City,
    string? State,
    bool InPerson,
    bool Online,
    double? DistanceMeters,
    decimal? TeleconsultationPrice,
    decimal? RatingAverage,
    long RatingCount,
    bool HasPhoto,
    long? PhotoVersion,
    DateTime? VerificationDate);
