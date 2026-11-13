namespace Medora.Application.UseCases.Patients.GetProfile;

public record PatientProfileOutput(
    Guid PatientId,
    string FullName,
    string? SocialName,
    string Email,
    string? Cpf,
    DateOnly BirthDate,
    string Phone,
    string? Phone2,
    string? CnsNumber,
    DateTime MemberSince,
    bool HasPhoto);
