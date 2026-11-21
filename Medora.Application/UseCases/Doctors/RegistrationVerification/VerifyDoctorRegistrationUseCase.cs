using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Doctors.RegistrationVerification;

/// <summary>
/// Primeira verificação do médico recém-cadastrado: era o trecho "council + CRMs + RQEs + status"
/// do RegisterDoctorUseCase, agora executado pelo worker.
///
/// Desfechos:
///  - conclusivo positivo  -> Approved (ou Pending, se algum RQE não tem especialidade mapeada)
///  - conclusivo negativo  -> Rejected + e-mail com o motivo (NÃO é exceção: não vai para a DLQ)
///  - inconclusivo         -> a exceção sobe até o worker, que chama RegisterInconclusive
/// </summary>
public class VerifyDoctorRegistrationUseCase(
    IDoctorVerificationRepository repository,
    ICouncilValidationService councilValidation,
    ISpecialtyQueries specialtyQueries,
    IProfessionalRegistrationQueries professionalRegistrationQueries,
    IEmailDispatcherService emailDispatcher,
    IUnitOfWork unit,
    TimeProvider clock,
    IUserQueries userQueries,
    IPersonQueries personQueries,
    ILogger<VerifyDoctorRegistrationUseCase> logger)
{
    public async Task Verify(Guid doctorId, CancellationToken ct)
    {
        var doctor = await repository.GetForVerificationAsync(doctorId, ct);


        // Idempotência: a entrega do RabbitMQ é "pelo menos uma vez", e o reconciliador pode reenfileirar.
        if (doctor is null || doctor.VerificationStatus != VerificationStatus.Pending)
            return;
        
        var email = doctor.Person.User.Email;
        var name = doctor.Person.FullName;

        var now = clock.GetUtcNow().UtcDateTime;

        var primary = doctor.ProfessionalRegistration.FirstOrDefault(r => r.CouncilType == CouncilType.CRM);
        if (primary is null)
        {
            await RejectAsync(doctor, "Nenhum CRM foi informado no cadastro.", now, name, email, ct);
            return;
        }

        // Pode levar de 1 a 5 minutos. Qualquer exceção aqui (timeout, 5xx, 429...) sobe para o worker.
        var crmRqes = await councilValidation.ValidateCrmAndRqeAsync(
            primary.CouncilNumber.Trim(),
            doctor.Person.FullName.Trim(),
            primary.CouncilState.Trim(),
            ct);

        if (crmRqes is null)
        {
            await RejectAsync(doctor,
                "Não foi possível validar o CRM. Verifique se o estado, o número do CRM e o seu nome estão corretos.",
                now, name, email, ct);
            return;
        }

        if (!crmRqes.Situation)
        {
            await RejectAsync(doctor,
                "Seu registro não está regular no CFM. Regularize sua situação e tente novamente.",
                now, name, email, ct);
            return;
        }
        
        var known = doctor.ProfessionalRegistration
            .Select(r => (Number: r.CouncilNumber.Trim(), State: r.CouncilState.Trim().ToUpperInvariant()))
            .ToHashSet();
        var additional = new List<ProfessionalRegistration>();

        foreach (var raw in crmRqes.Crms)
        {
            var parts = raw.Split('-', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
                continue;

            var state = parts[0].ToUpperInvariant();
            var number = parts[1];
            
            if (!known.Add((number, state)))
                continue;

            if (await professionalRegistrationQueries.IsRegistrationAlreadyRegistered(number, state))
            {
                await RejectAsync(doctor,
                    "Um dos seus registros profissionais já está vinculado a outra conta. Use a sua conta existente.",
                    now, name, email, ct);
                return;
            }

            var registration = new ProfessionalRegistration { DoctorId = doctor.Id };
            registration.SetRegistration(CouncilType.CRM, number, state);
            additional.Add(registration);
        }
        
        var rqes = crmRqes.Rqes
            .Select(TryParseRqe)
            .Where(r => r is not null)
            .Select(r => r!.Value)
            .ToList();

        var specialtiesMap = await specialtyQueries.GetSpecialtiesIdsByNames(
            rqes.Select(r => r.Specialty).Distinct().ToList());

        var needsSpecialtyReview = false;
        var rqeDoctors = new List<RqeDoctor>();

        foreach (var (specialty, code) in rqes)
        {
            if (specialtiesMap.TryGetValue(specialty, out long specialtyId))
            {
                var rqeDoctor = new RqeDoctor { SpecialtyId = specialtyId };
                rqeDoctor.SetRqeCode(code);
                rqeDoctors.Add(rqeDoctor);
            }
            else
            {
                needsSpecialtyReview = true;
            }
        }

        foreach (var registration in additional)
            doctor.ProfessionalRegistration.Add(registration);
        foreach (var rqeDoctor in rqeDoctors)
            doctor.RqeDoctors.Add(rqeDoctor);
        
        doctor.RegisterConclusiveVerification(
            needsSpecialtyReview ? DoctorStatus.Pending : DoctorStatus.Approved, now);

        await unit.CommitAsync(ct);
        

        await TryNotifyAsync(doctor.Id, () => emailDispatcher.SendDoctorVerificationApprovedAsync(email, name, needsSpecialtyReview, "https://localhost:5173/login"));
    }

    /// <summary>
    /// Chamado pelo worker quando a consulta ao conselho não teve resposta conclusiva. Mantém o médico
    /// como está e grava o agendamento (o EnqueuePendingRegistrationsJob reenfileira quando vencer).
    /// Devolve nulo se a verificação não está mais em andamento.
    /// </summary>
    public async Task<RegistrationRetrySchedule?> RegisterInconclusive(Guid doctorId,  CancellationToken ct)
    {
        var doctor = await repository.GetForVerificationAsync(doctorId, ct);

        if (doctor is null || doctor.VerificationStatus != VerificationStatus.Pending)
            return null;

        doctor.RegisterInconclusiveVerification(clock.GetUtcNow().UtcDateTime);
        await unit.CommitAsync(ct);

        return new RegistrationRetrySchedule(
            doctor.InconclusiveVerificationAttempts,
            doctor.FirstInconclusiveVerificationAt ?? clock.GetUtcNow().UtcDateTime,
            doctor.NextVerificationAttemptAt);
    }

    private async Task RejectAsync(Doctor doctor, string reason, DateTime now, string name, string email, CancellationToken ct)
    {
        doctor.RegisterConclusiveVerification(DoctorStatus.Rejected, now);
        await unit.CommitAsync(ct);

        await TryNotifyAsync(doctor.Id, () => emailDispatcher.SendDoctorVerificationRejectedAsync(email, name,  reason));
    }

    private async Task TryNotifyAsync(Guid doctorId, Func<Task> notify)
    {
        try
        {
            await notify();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Verificação do médico {DoctorId} concluída, mas a notificação falhou", doctorId);
        }
    }

    private static (string Specialty, string Code)? TryParseRqe(string entry)
    {
        var index = entry.LastIndexOf(';');
        if (index < 0)
            return null;

        var specialty = entry[..index].Trim();
        var code = entry[(index + 1)..].Trim();

        return specialty.Length > 0 && code.Length > 0 ? (specialty, code) : null;
    }
}