using FluentValidation;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.Patients.UpdateProfile;

public class UpdatePatientProfileUseCase(
    IValidator<UpdatePatientProfileInput> validator,
    IPersonRepository personRepository,
    IUnitOfWork unitOfWork)
{
    public async Task Execute(UpdatePatientProfileInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var person = await personRepository.GetPatientPersonByUserId(input.UserId)
            ?? throw new NotFoundException("Paciente não encontrado.");

        person.FullName = input.FullName.Trim();
        person.SocialName = string.IsNullOrWhiteSpace(input.SocialName) ? null : input.SocialName.Trim();
        person.Phone = input.Phone;
        person.Phone2 = string.IsNullOrWhiteSpace(input.Phone2) ? null : input.Phone2;

        await unitOfWork.CommitAsync();
    }
}
