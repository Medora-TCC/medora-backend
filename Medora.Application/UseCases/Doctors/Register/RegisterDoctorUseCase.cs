using FluentValidation;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services.Security;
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
    IDoctorRepository doctorRepository,
    ISpecialtyQueries specialtyQueries,
    IHashService hashService,
    IRoleQueries roleQueries,
    IValidator<DoctorRegistration> validator,
    IUnitOfWork unit,
    IProfessionalRegistrationQueries professionalRegistrationQueries)
{

    public async Task<ResponseDoctor> Register(DoctorRegistration dto)
    {

        var validationResult = await validator.ValidateAsync(dto);

        if (!validationResult.IsValid)
            throw new ValidationException(validationResult.Errors);


        if (await userQueries.GetUserCredentials(dto.Email) is not null)
            throw new AccessViolationException("Usuário já cadastrado, " +
                "por favor logue em sua conta ou tente com outro Email");

        var crmRqes = await councilValidation.ValidateCrmAndRqeAsync(
            dto.Crm.Trim(),
            dto.FullName.Trim(),
            dto.CrmState.Trim());

        if (crmRqes is null)
            throw new ArgumentException("Não foi possível validar o CRM, por favor verifique se o estado e o CRM e o seu nome estão corretos.");

        if (!crmRqes.Situation)
            throw new ArgumentException("Você não está apto para usar o nosso software, por favor arrume a sua situação no CFM");

        var doctorRole = await roleQueries.GetByNameAsync("DOUTOR");

        if (doctorRole is null)
            throw new InvalidOperationException("Role 'DOUTOR' não encontrada. Verifique o seed do banco.");

        var user = new User
        {
            Email = dto.Email,
            HashedPassword = hashService.HashPassword(dto.Password),
            IsEmailVerified = false
        };
        unit.Attach(doctorRole);
        user.SetRole(doctorRole);

        var birth = DateOnly.FromDateTime(dto.BirthDate);

        var person = new Person
        {
            FullName = dto.FullName,
            BirthDate = DateOnly.FromDateTime(dto.BirthDate),
            Sex = dto.Sex,
            Race = dto.Race,
            Phone = dto.Phone,
            User = user,
        };

        if (dto.Nationality is not "BR")
        {
            Foreigner foreigner = new Foreigner
            {
                PersonId = person.Id,
                BirthCountry = dto!.Foreigner!.BirthCountry,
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

        var doctor = new Doctor
        {
            PersonId = person.Id,
            Person = person,
            RqeDoctors = new List<RqeDoctor>()
        };

        var professionalRegistration = new ProfessionalRegistration();
        List<ProfessionalRegistration> professionalRegistrations = new List<ProfessionalRegistration>();
        
        professionalRegistration.SetRegistration(CouncilType.CRM, dto.Crm, dto.CrmState);
        professionalRegistration.DoctorId = doctor.Id;
        
        List<CrmsResponse> crmsResponses = new List<CrmsResponse>
        {
            { new CrmsResponse (dto.CrmState,dto.Crm) }
        };
        professionalRegistrations.Add(professionalRegistration);
        foreach (var crm in crmRqes.Crms)
        {
            var crmSplited = crm.Split("-");

            string crmState = crmSplited[0].Trim();
            string crmNumber = crmSplited[1].Trim();
            if(await professionalRegistrationQueries.IsRegistrationAlreadyRegistered(crmNumber, crmState))
            {
                throw new ArgumentException("crm ja esta cadastrado, por favor use a sua conta");
            }
            professionalRegistration = new ProfessionalRegistration
            {
                DoctorId = doctor.Id,
            };

            professionalRegistration.SetRegistration(CouncilType.CRM, crmNumber, crmState);
            professionalRegistrations.Add(professionalRegistration);
            crmsResponses.Add(new CrmsResponse(crmState, crmNumber));
        }

        doctor.ProfessionalRegistration = professionalRegistrations;

        await doctorRepository.Register(doctor);

        var specialtyNames = crmRqes.Rqes.Select(r => r.Split(";")[0].Trim()).ToList();

        var specialtiesMap = await specialtyQueries.GetSpecialtiesIdsByNames(specialtyNames);

        doctor.Status = DoctorStatus.Approved;

        List<RqeResponse> rqesResponse = new List<RqeResponse>();
        foreach (var rqe in crmRqes.Rqes)
        {
            var rqesSplited = rqe.Split(";");
            string specialtyName = rqesSplited[0].Trim();
            string rqeNumber = rqesSplited[1].Trim();

            rqesResponse.Add(new RqeResponse(specialtyName,rqeNumber));

            if (specialtiesMap.TryGetValue(specialtyName, out long specialtyId))
            {
                var rqeDoctor = new RqeDoctor { SpecialtyId = specialtyId };
                rqeDoctor.SetRqeCode(rqeNumber);
                
                doctor.RqeDoctors.Add(rqeDoctor);
                
                doctor.Status = DoctorStatus.Approved;
            }
            else
            {
                doctor.Status = DoctorStatus.Pending;
            }
        }

        await unit.CommitAsync();

        return new ResponseDoctor(user.Id, dto.FullName, dto.Email, rqesResponse, crmsResponses, doctor.Status);
        
    }
}
