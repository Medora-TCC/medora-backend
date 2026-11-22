using FluentValidation;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.Messages;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Doctors.Register;

/// <summary>
/// Cadastro rápido e assíncrono: só valida, grava o médico como "verificação pendente" e enfileira a
/// consulta ao conselho (que leva de 1 a 5 minutos) em QueueNames.DoctorRegistration. A verificação em si
/// roda no worker: ver VerifyDoctorRegistrationUseCase.
/// </summary>
public class RegisterDoctorUseCase(
    IUserQueries userQueries,
    IDoctorRepository doctorRepository,
    IHashService hashService,
    IRoleQueries roleQueries,
    IValidator<DoctorRegistration> validator,
    IUnitOfWork unit,
    IProfessionalRegistrationQueries professionalRegistrationQueries,
    IPersonQueries personQueries,
    IEmailDispatcherService sendEmail,
    IGeocodingService geocodingService,
    IMessageBus messageBus,
    TimeProvider timeProvider,
    ILogger<RegisterDoctorUseCase> logger)
{

    public async Task<ResponseDoctor> Register(DoctorRegistration dto)
    {

        var validationResult = await validator.ValidateAsync(dto);

        if (!validationResult.IsValid)
            throw new ValidationException(validationResult.Errors);


        if (await userQueries.GetUserCredentials(dto.Email) is not null)
            throw new ArgumentException("Esse Email ja está sendo usado, por favor utilize outro.");

        var crmNumber = dto.Crm.Trim();
        var crmState = dto.CrmState.Trim().ToUpperInvariant();

        // Falha rápida, só com o banco: o usuário descobre agora, e não minutos depois por e-mail.
        if (await professionalRegistrationQueries.IsRegistrationAlreadyRegistered(crmNumber, crmState))
            throw new ArgumentException("Esse CRM já está cadastrado, por favor utilize a sua conta.");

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
            var foreignerDto = dto.Foreigner
                ?? throw new ArgumentException("Os dados de estrangeiro são obrigatórios para quem não é brasileiro.");

            Foreigner foreigner = new Foreigner
            {
                PersonId = person.Id,
                BirthCountry = foreignerDto.BirthCountry,
            };

            foreigner.SetPassportDetails(
                foreignerDto.PassportNumber,
                foreignerDto.PassportIssuerCountry,
                foreignerDto.PassportIssueDate,
                foreignerDto.PassportExpirationDate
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

        var now = timeProvider.GetUtcNow().UtcDateTime;

        // Ainda não verificado: Status = Pending, VerificationStatus = Pending e VerificationDate nula.
        // LastQueuedVerificationAt marca "enfileirado agora"; se o publish abaixo falhar, o
        // EnqueuePendingRegistrationsJob reenfileira quando esse horário ficar velho.
        var doctor = new Doctor
        {
            PersonId = person.Id,
            Person = person,
            RqeDoctors = new List<RqeDoctor>(),
            Status = DoctorStatus.Pending,
            VerificationStatus = VerificationStatus.Pending,
            LastQueuedVerificationAt = now,
        };
        
        doctor.MarkAwaitingFirstVerification();

        // Só o CRM informado. Os demais CRMs e os RQEs entram quando o conselho confirmar (no worker).
        var professionalRegistration = new ProfessionalRegistration { DoctorId = doctor.Id };
        professionalRegistration.SetRegistration(CouncilType.CRM, crmNumber, crmState);
        doctor.ProfessionalRegistration = new List<ProfessionalRegistration> { professionalRegistration };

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

        await doctorRepository.Register(doctor);
        await unit.CommitAsync();
        
        await TryEnqueueVerificationAsync(doctor.Id);
        await TrySendVerificationEmailAsync(user.Id, dto.Email);

        return new ResponseDoctor(user.Id, doctor.Status);
    }

    private async Task TryEnqueueVerificationAsync(Guid doctorId)
    {
        try
        {
            await messageBus.PublishBatchAsync(
                QueueNames.DoctorRegistration,
                new[] { new DoctorRegistrationVerificationMessage(Guid.NewGuid(), doctorId) },
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Falha ao enfileirar a verificação do médico {DoctorId}. O EnqueuePendingRegistrationsJob vai reenfileirar",
                doctorId);
        }
    }
    private async Task TrySendVerificationEmailAsync(Guid userId, string email)
    {
        try
        {
            await sendEmail.SendVerificationEmailAsync(userId.ToString(), email, MfaAction.EmailVerification);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cadastro do usuário {UserId} salvo, mas o e-mail de verificação falhou", userId);
        }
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