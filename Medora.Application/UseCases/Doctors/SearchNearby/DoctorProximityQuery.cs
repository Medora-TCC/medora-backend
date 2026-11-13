namespace Medora.Application.UseCases.Doctors.SearchNearby;

public sealed record DoctorProximityQuery(
    Guid DoctorId,
    string DoctorName,
    string? Specialty,
    double DistanceMeters,
    string AddressSummary,
    DateTime? VerificationDate);
