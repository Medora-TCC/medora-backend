using FluentValidation;

namespace Medora.Application.UseCases.Doctors.ListDoctors;

public class ListDoctorsInputValidator : AbstractValidator<ListDoctorsInput>
{
    public ListDoctorsInputValidator()
    {
        RuleFor(input => input)
            .Must(input => (input.Latitude is null) == (input.Longitude is null))
            .WithMessage("Latitude e longitude devem ser informadas juntas.");

        RuleFor(input => input.Latitude)
            .InclusiveBetween(-90, 90)
            .When(input => input.Latitude is not null)
            .WithMessage("A latitude deve estar entre -90 e 90.");

        RuleFor(input => input.Longitude)
            .InclusiveBetween(-180, 180)
            .When(input => input.Longitude is not null)
            .WithMessage("A longitude deve estar entre -180 e 180.");
    }
}
