using Medora.Application.Helpers;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Patients.Register.Dtos;
using Medora.Domain.Models;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Text;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Patients.Register;

public class PatientRegisterUseCase(
    IUserRepository userRepository,
    IUserQueries userQueries,
    IHashService hashService,
    IPersonQueries personQueries,
    IPersonRepository personRepository,
    IRoleQueries roleQueries,
    IPatientRepository patientsRepository,
    ILegalGuardianRepository legalGuardianRepository,
    IUnitOfWork unit,
    IEmailDispatcherService SendEmail
    )
{

    public async Task<PatientReturn> RegisterPatient(RegisterPatient dto)
    {
        if (await userQueries.GetUserCredentials(dto.Email) is not null)
            throw new ArgumentException("Esse Email ja está sendo usado, por favor utilize outro.");

        var user = new User
        {
            Email = dto.Email,
            HashedPassword = hashService.HashPassword(dto.Password),
            IsEmailVerified = false
        };

        var patientRole = await roleQueries.GetByNameAsync("PATIENT");

        if (patientRole is null)
            throw new ArgumentException("Role 'PATIENT' não encontrada. Verifique o seed do banco.");
        
        unit.Attach(patientRole);
        user.SetRole(patientRole);

        await userRepository.Register(user);

        var today = DateTime.UtcNow;
        int age = today.Year - dto.BirthDate.Year;

        if (dto.BirthDate.Date > today.AddYears(-age))
        {
            age--;
        }

        
        var person = new Person
        {
            FullName = dto.FullName,
            BirthDate = DateOnly.FromDateTime(dto.BirthDate),
            Sex = dto.Sex,
            Race = Race.None, // raça/cor saiu do cadastro: fica sempre indefinida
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
        Patient patient = new Patient
        {
            PersonId = person.Id
        };

        if (age < 18 && dto.LegalGuardian is null)
            throw new ArgumentException("Voce precisa dizer quem é o seu guardiao legal");
        else if (age < 18 && dto.LegalGuardian is not null)
        {
            var legalGuardian = new Domain.Models.LegalGuardian
            {
                PatientId = patient.Id,
            };
            legalGuardian.SetGuardian(dto.LegalGuardian.Fullname, dto.LegalGuardian.cpf, dto.LegalGuardian.RelationShipType);
            await legalGuardianRepository.Register(legalGuardian);
        }

        patient.SetCnsNumber(dto.CnsNumber);

        await personRepository.Register(person);

        if (age < 18)
        {
            if (dto.LegalGuardian is null)
                throw new ArgumentException("Voce precisa de um guardiao legal pois é de menor");

            var legalGuardian = new Domain.Models.LegalGuardian
            {
                PatientId = patient.Id,
            };

            legalGuardian.SetGuardian(dto.LegalGuardian.Fullname,
                dto.LegalGuardian.cpf,
                dto.LegalGuardian.RelationShipType);
        }

        await patientsRepository.Register(patient);
        await unit.CommitAsync();

        await SendEmail.SendVerificationEmailAsync(user.Id.ToString(), dto.Email, MfaAction.EmailVerification);

        return new PatientReturn
        {
            UserId = user.Id,
            FullName = dto.FullName,
            Email = dto.Email,
            CnsNumber = dto.CnsNumber,
            LegalGuardian = dto.LegalGuardian,
            Nationality = dto.Nationality,
        };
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

