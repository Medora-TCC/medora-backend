namespace Medora.Application.UseCases.Doctors.GetDoctorDetail;

public record DoctorDetailQuery(
    Guid DoctorId,
    string DoctorName,
    string? Specialties,
    string? Street,
    string? Number,
    string? Neighborhood,
    string? City,
    string? State,
    string? PostalCode,
    string? Complement,
    bool InPerson,
    bool Online,
    long TotalConsultations,
    decimal? TeleconsultationPrice,
    decimal? RatingAverage,
    long RatingCount,
    bool HasPhoto,
    long? PhotoVersion,
    DateTime? VerificationDate);
