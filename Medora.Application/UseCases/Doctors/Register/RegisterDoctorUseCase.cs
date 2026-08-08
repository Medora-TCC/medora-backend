using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Security;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Register;

public class RegisterDoctorUseCase(
    IUserQueries userQueries,
    ICouncilValidationService councilValidation,
    IUserRepository userRepository,
    IPersonRepository personRepository,
    IDoctorRepository doctorRepository,
    IProfessionalRegistrationRepository professionalRegRepository,
    ISpecialtyQueries specialtyQueries,
    IRqeDoctorsRepository rqeDoctorsRepository,
    IHashService hashService)
{
    private static readonly HttpClient client = new HttpClient();

    public async Task Register(DoctorRegistration dto)
    {

        if (await userQueries.GetUserCredentials(dto.Email) is not null)
            throw new AccessViolationException("Usuário já cadastrado, " +
                "por favor logue em sua conta ou tente com outro Email");

        var crmRqes = await councilValidation.ValidateCrmAndRqeAsync(
            dto.Crm.Trim(),
            dto.RqeNumber.Trim(),
            dto.CrmState.Trim());

        if (crmRqes.Situation)
            throw new ArgumentException("Você não está apto para usar o nosso software, por favor arrume a sua situação no CFM");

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

        if (dto.Nationality is not "BR")
        {
            Foreigner foreigner = new Foreigner
            {
                PersonId = person.Id,
                BirthCountry = dto.Foreigner.BirthCountry,
            };

            foreigner.SetPassportDetails(
                dto.Foreigner.PassportNumber,
                dto.Foreigner.PassportIssuerCountry,
                dto.Foreigner.PassportIssueDate,
                dto.Foreigner.PassportExpirationDate
                );
            
            person.SetIdentity(dto.Cpf, dto.Nationality, foreigner);
        }else
        {
            person.SetIdentity(dto.Cpf, dto.Nationality, null);
        }
        await personRepository.Register(person);

        var doctor = new Doctor
        {
            PersonId = person.Id,
        };

        await doctorRepository.Register(doctor);

        var professionalRegistration = new ProfessionalRegistration();

        professionalRegistration.SetRegistration(CouncilType.CRM, dto.Crm, dto.CrmState);
        professionalRegistration.DoctorId = doctor.Id;

        await professionalRegRepository.Register(professionalRegistration);

        foreach (var crm in crmRqes.Crms)
        {
            var crmSplited = crm.Split("-");

            string crmState = crmSplited[0].Trim();
            string crmNumber = crmSplited[1].Trim();
            professionalRegistration.SetRegistration(CouncilType.CRM, crmNumber, crmState);
        }

        var specialtyNames = crmRqes.Rqes.Select(r => r.Split(";")[0].Trim()).ToList();

        var specialtiesMap = await specialtyQueries.GetSpecialtiesIdsByNames(specialtyNames);

        foreach (var rqe in crmRqes.Rqes)
        {
            var rqesSplited = rqe.Split(";");
            string specialtyName = rqesSplited[0].Trim();
            string rqeNumber = rqesSplited[1].Trim();

            if (specialtiesMap.TryGetValue(specialtyName, out long specialtyId))
            {
                var rqeDoctor = new RqeDoctor { SpecialtyId = specialtyId };
                rqeDoctor.SetRqeCode(rqeNumber);

                doctor.RqeDoctors.Add(rqeDoctor);
            }
            else
            {
                
            }
        }

    }
}
