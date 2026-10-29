using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.UpdateProfile.ContactUpdate;

public class UpdateContactUseCase(IPersonRepository personRepository, IUnitOfWork unitOfWork)
{
    public async Task Execute(Guid userId, UpdateContactRequest request)
    {
        var person = await personRepository.GetByUserId(userId)
            ?? throw new NotFoundException("Dados pessoais não encontrados.");

        person.UpdateContact(
            request.Phone, request.Phone2, request.SocialName,
            request.Gender, request.Race, request.TimeZoneId);

        await unitOfWork.CommitAsync();
    }
}