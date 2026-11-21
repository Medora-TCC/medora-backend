namespace Medora.Application.UseCases.Doctors.CorrectRegistration;

public record CorrectRegistrationInput(string Crm, string CrmState, string? FullName = null);