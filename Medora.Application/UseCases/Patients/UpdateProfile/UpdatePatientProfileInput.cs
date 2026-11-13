namespace Medora.Application.UseCases.Patients.UpdateProfile;

// E-mail, CPF e data de nascimento ficam de fora: mudam identidade e login, não são edição de perfil
public record UpdatePatientProfileInput(
    Guid UserId,
    string FullName,
    string? SocialName,
    string Phone,
    string? Phone2);
