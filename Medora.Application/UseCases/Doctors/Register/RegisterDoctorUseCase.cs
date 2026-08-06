using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Security;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Register;

public class RegisterDoctorUseCase(
    IUserQueries userQueries,
    IUserRepository userRepository,
    IPersonRepository personRepository,
    IHashService hashService)
{
    public async Task Register(DoctorRegistration dto)
    {
        if (await userQueries.GetUserCredentials(dto.Email) is not null)
            throw new AccessViolationException("Usuário já cadastrado, " +
                "por favor logue em sua conta ou tente com outro Email");

        // TODO: Validar CRM e rqe no começo pra ter maior desempenho

        var user = new User
        {
            Email = dto.Email,
            HashedPassword = hashService.HashPassword(dto.Password),
            IsEmailVerified = false
        };

        await userRepository.Register(user);
        var birth = DateOnly.FromDateTime(dto.BirthDate);
        var person = new Person
        {
            FullName = dto.FullName,
            BirthDate = DateOnly.FromDateTime(dto.BirthDate),
            Sex = dto.Sex,
            Race = dto.Race,
            Phone = dto.Phone
        };

        person.SetIdentity(dto.Cpf, dto.Nationality, null);
        await personRepository.Register(person);

        var professionalRegistration = new ProfessionalRegistration();

        professionalRegistration.SetRegistration(CouncilType.CRM, dto.Crm, dto.CrmState);


        


        //return 
    }
}
