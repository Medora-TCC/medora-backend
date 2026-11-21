using FluentValidation;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Doctors.CorrectRegistration;

public class CorrectDoctorRegistrationUseCase(
    IDoctorVerificationRepository repository,
    IProfessionalRegistrationQueries professionalRegistrationQueries,
    IValidator<CorrectRegistrationInput> validator,
    IUnitOfWork unit,
    IMessageBus messageBus,
    TimeProvider clock,
    ILogger<CorrectDoctorRegistrationUseCase> logger)
{
    public async Task<CorrectRegistrationOutput> Execute(
        Guid userId, CorrectRegistrationInput input, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(input, ct);
        if (!validation.IsValid)
            throw new ValidationException(validation.Errors);

        var doctor = await repository.GetForCorrectionAsync(userId, ct)
                     ?? throw new ArgumentException("Cadastro de médico não encontrado.");

        if (!doctor.CanCorrectRegistration)
        {
            throw new ArgumentException(
                doctor.RegistrationCorrectionAttempts >= Doctor.MaxRegistrationCorrectionAttempts
                    ? "Você atingiu o limite de correções. Entre em contato com o suporte."
                    : "Seu cadastro não está aguardando correção.");
        }

        var number = input.Crm.Trim();
        var state = input.CrmState.Trim().ToUpperInvariant();

        var primary = doctor.ProfessionalRegistration.FirstOrDefault(r => r.CouncilType == CouncilType.CRM);
        var registrationChanged = primary is null
                                  || primary.CouncilNumber.Trim() != number
                                  || !string.Equals(primary.CouncilState.Trim(), state, StringComparison.OrdinalIgnoreCase);

        if (registrationChanged)
        {
            // Falha rápida, só com o banco. O CRM atual do próprio médico fica de fora (registrationChanged).
            if (await professionalRegistrationQueries.IsRegistrationAlreadyRegistered(number, state))
                throw new ArgumentException("Esse CRM já está cadastrado em outra conta, por favor utilize a sua conta.");

            if (primary is null)
            {
                primary = new ProfessionalRegistration { DoctorId = doctor.Id };
                primary.SetRegistration(CouncilType.CRM, number, state);
                doctor.ProfessionalRegistration.Add(primary);
            }
            else
            {
                primary.SetRegistration(CouncilType.CRM, number, state);
            }
        }

        if (!string.IsNullOrWhiteSpace(input.FullName))
            doctor.Person.FullName = input.FullName.Trim();

        doctor.ResubmitForVerification(clock.GetUtcNow().UtcDateTime);

        // Se dois pedidos simultâneos passarem pelo guard acima, o segundo commit deve falhar: veja a
        // nota de concorrência (xmin) no Doctor. O front também desabilita o botão durante o envio.
        await unit.CommitAsync(ct);

        await TryEnqueueVerificationAsync(doctor.Id);

        return new CorrectRegistrationOutput(
            doctor.Status,
            doctor.VerificationStatus,
            doctor.CorrectionAttemptsLeft);
    }

    // Best-effort: o commit já deixou o médico Pending com LastQueuedVerificationAt = agora; se o publish
    // falhar, o EnqueuePendingRegistrationsJob reenfileira quando esse horário ficar velho.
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
                "Correção do médico {DoctorId} salva, mas o enfileiramento falhou. O EnqueuePendingRegistrationsJob vai reenfileirar",
                doctorId);
        }
    }
}