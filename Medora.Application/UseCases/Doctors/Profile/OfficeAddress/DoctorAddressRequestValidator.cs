using FluentValidation;
using System.Text.RegularExpressions;

namespace Medora.Application.UseCases.Doctors.Profile.OfficeAddress;

// Mesmas regras do card de endereço do portal do médico (addressValidation.ts).
// Se o CEP existe de fato quem confere é o portal (ViaCEP); aqui ficam as regras de formato.
public partial class DoctorAddressRequestValidator : AbstractValidator<DoctorAddressRequest>
{
    private static readonly HashSet<string> BrazilStates =
    [
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
        "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO",
    ];

    public DoctorAddressRequestValidator()
    {
        RuleFor(a => a.PostalCode)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O CEP do endereço é obrigatório.")
            .Matches("^[0-9]{8}$").WithMessage("O CEP deve ter 8 números, sem traço.")
            .Must(cep => !RepeatedDigits().IsMatch(cep)).WithMessage("CEP inválido.");

        RuleFor(a => a.Street)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A rua do endereço é obrigatória.")
            .MinimumLength(3).WithMessage("O nome da rua está muito curto.")
            .MaximumLength(100).WithMessage("A rua deve ter no máximo 100 caracteres.")
            .Must(HasLetter).WithMessage("O nome da rua precisa ter letras.");

        RuleFor(a => a.Number)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O número do endereço é obrigatório (use S/N se não houver).")
            .MaximumLength(8).WithMessage("O número deve ter no máximo 8 caracteres.")
            .Must(n => n.Trim().Equals("S/N", StringComparison.OrdinalIgnoreCase) || HouseNumber().IsMatch(n.Trim()))
            .WithMessage("Informe só o número (ex.: 120, 120A) ou S/N.");

        RuleFor(a => a.Complement)
            .MaximumLength(100).WithMessage("O complemento deve ter no máximo 100 caracteres.");

        RuleFor(a => a.Neighborhood)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O bairro do endereço é obrigatório.")
            .MinimumLength(2).WithMessage("O nome do bairro está muito curto.")
            .MaximumLength(100).WithMessage("O bairro deve ter no máximo 100 caracteres.")
            .Must(HasLetter).WithMessage("O nome do bairro precisa ter letras.");

        RuleFor(a => a.City)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A cidade do endereço é obrigatória.")
            .MinimumLength(2).WithMessage("O nome da cidade está muito curto.")
            .MaximumLength(100).WithMessage("A cidade deve ter no máximo 100 caracteres.")
            .Matches(@"^[\p{L}\s'.-]+$").WithMessage("A cidade deve ter só letras.")
            .Must(HasLetter).WithMessage("O nome da cidade precisa ter letras.");

        RuleFor(a => a.State)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O estado do endereço é obrigatório.")
            .Must(uf => BrazilStates.Contains(uf.ToUpperInvariant())).WithMessage("Estado inválido.");
    }

    private static bool HasLetter(string? value) => value is not null && value.Any(char.IsLetter);

    [GeneratedRegex(@"^(\d)\1{7}$")]
    private static partial Regex RepeatedDigits();

    // começa com algarismo e pode ter letra, barra, hífen ou espaço (ex.: 120, 120A, 12-B)
    [GeneratedRegex(@"^\d[\dA-Za-z\s/-]*$")]
    private static partial Regex HouseNumber();
}
