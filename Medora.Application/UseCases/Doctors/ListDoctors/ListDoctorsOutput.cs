namespace Medora.Application.UseCases.Doctors.ListDoctors;

public record DoctorListItemOutput(
    Guid Id,
    string Name,
    IReadOnlyList<string> Specialties,
    string? City,
    string? State,
    bool InPerson,
    bool Online,
    double? DistanceMeters);
