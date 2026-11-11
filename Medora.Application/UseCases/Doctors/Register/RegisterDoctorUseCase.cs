using FluentValidation;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Auth.Login;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using FluentValidation.Results;
using System.Net.Http;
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
    IProfessionalRegistrationQueries professionalRegistrationQueries,
    IPersonQueries personQueries,
    IEmailDispatcherService SendEmail,
    IGeocodingService geocodingService,
    TimeProvider timeProvider)
{

    public async Task<ResponseDoctor> Register(DoctorRegistration dto)
    {

        var validationResult = await validator.ValidateAsync(dto);

        if (!validationResult.IsValid)
            throw new ValidationException(validationResult.Errors);


        if (await userQueries.GetUserCredentials(dto.Email) is not null)
            throw new ArgumentException("Esse Email ja está sendo usado, por favor utilize outro.");

        var crmRqes = await councilValidation.ValidateCrmAndRqeAsync(
            dto.Crm.Trim(),
            dto.FullName.Trim(),
            dto.CrmState.Trim());

        if (crmRqes is null)
            throw new ArgumentException("Não foi possível validar o CRM, por favor verifique se o estado e o CRM e o seu nome estão corretos.");

        if (!crmRqes.Situation)
            throw new ArgumentException("Você não está apto para usar o nosso software, por favor arrume a sua situação no CFM");

        var doctorRole = await roleQueries.GetByNameAsync("DOCTOR");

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

        var person = new Person
        {
            FullName = dto.FullName,
            BirthDate = dto.BirthDate,
            Sex = dto.Sex,
            Race = dto.Race,
            Phone = dto.Phone,
            User = user,
        };

        if (dto.Nationality is "BR")
        {
            if (dto.Cpf is null)
                throw new ArgumentException("cpf nao pode ser vazio, se voce for um brasileiro");

            if (!ValidateCpf(dto.Cpf))
                throw new ArgumentException("Cpf invalido, por favor coloque um cpf valido");

            if (await personQueries.IsCpfNationalittyRegisteredAlready(dto.Cpf))
                throw new ArgumentException("cpf ja cadastrado, por favor utilize a sua conta");

            person.SetIdentity(dto.Cpf, dto.Nationality, null);

        }
        else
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

            if (dto.Cpf is not null)
            {
                if (!ValidateCpf(dto.Cpf))
                    throw new ArgumentException("Cpf invalido, por favor coloque um cpf valido");

                if (await personQueries.IsCpfNationalittyRegisteredAlready(dto.Cpf))
                    throw new ArgumentException("cpf ja cadastrado, por favor utilize a sua conta");
            }

            person.SetIdentity(dto.Cpf, dto.Nationality, foreigner);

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

        if (dto.Address is not null)
        {
            var address = new Address
            {
                DoctorId = doctor.Id,
                Doctor = doctor
            };

            address.SetAddress(
                dto.Address.Street!,
                dto.Address.Number!,
                dto.Address.Neighborhood!,
                dto.Address.City!,
                dto.Address.State!,
                dto.Address.PostalCode!,
                dto.Address.Complement ?? string.Empty);

            try
            {
                var geocodingResult = await geocodingService.GeocodeAsync(
                    new GeocodingAddress(
                        dto.Address.Street!,
                        dto.Address.Number!,
                        dto.Address.Neighborhood!,
                        dto.Address.City!,
                        dto.Address.State!,
                        dto.Address.PostalCode!,
                        dto.Address.Complement));

                if (geocodingResult is null)
                {
                    throw new ValidationException(new[]
                    {
                        new ValidationFailure("Address", "Não foi possível encontrar o endereço informado.")
                    });
                }

                address.SetLocation(geocodingResult.Latitude, geocodingResult.Longitude);
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }
            catch (GeocodingUnavailableException)
            {
            }

            doctor.Address = address;
        }

        // O CRM acabou de ser confirmado no conselho: essa é a primeira verificação do médico.
        doctor.MarkCredentialsVerified(timeProvider.GetUtcNow().UtcDateTime);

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
        
        await SendEmail.SendVerificationEmailAsync(user.Id.ToString(), dto.Email, MfaAction.EmailVerification);
        return new ResponseDoctor(user.Id, doctor.Status);
        
    }

    private bool ValidateCpf(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            return false;

        var cleanedCpf = new string(cpf.Where(char.IsDigit).ToArray());

        if (cleanedCpf.Length != 11)
            return false;

        if (cleanedCpf.Distinct().Count() == 1)
            return false;

        int[] multiplier1 = new int[9] { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
        var tempCpf = cleanedCpf[..9];
        var sum = 0;

        for (var i = 0; i < 9; i++)
            sum += (tempCpf[i] - '0') * multiplier1[i];

        var remainder = sum % 11;
        var digit1 = remainder < 2 ? 0 : 11 - remainder;

        int[] multiplier2 = new int[10] { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };
        tempCpf += digit1;
        sum = 0;

        for (var i = 0; i < 10; i++)
            sum += (tempCpf[i] - '0') * multiplier2[i];

        remainder = sum % 11;
        var digit2 = remainder < 2 ? 0 : 11 - remainder;

        return cleanedCpf.EndsWith($"{digit1}{digit2}");
    }
}
