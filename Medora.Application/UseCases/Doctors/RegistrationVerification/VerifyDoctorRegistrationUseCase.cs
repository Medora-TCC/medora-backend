using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.UseCases.Doctors.Register.CrmRqeData;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Doctors.RegistrationVerification;

public enum RegistrationVerificationResult
{
    /// <summary>Mensagem duplicada ou médico já processado: nada foi feito.</summary>
    Skipped,
    Approved,
    /// <summary>Aprovado pelo conselho, mas com RQE sem especialidade mapeada: fica Pending para revisão.</summary>
    PendingSpecialtyReview,
    Rejected
}

public record RegistrationVerificationOutcome(RegistrationVerificationResult Result, string? Reason = null);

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
    ILogger<VerifyDoctorRegistrationUseCase> logger)
{
    public async Task<RegistrationVerificationOutcome> Verify(Guid doctorId, CancellationToken ct)
    {
        var doctor = await repository.GetForVerificationAsync(doctorId, ct);


        // Idempotência: a entrega do RabbitMQ é "pelo menos uma vez", e o reconciliador pode reenfileirar.
        if (doctor is null || doctor.VerificationStatus != VerificationStatus.Pending)
            return new RegistrationVerificationOutcome(RegistrationVerificationResult.Skipped);

        var email = doctor.Person.User.Email;
        var name = doctor.Person.FullName;

        var now = clock.GetUtcNow().UtcDateTime;

        var primary = doctor.ProfessionalRegistration.FirstOrDefault(r => r.CouncilType == CouncilType.CRM);
        if (primary is null)
        {
            return await RejectAsync(doctor, "Nenhum CRM foi informado no cadastro.", now, name, email, ct);
        }

        // Pode levar de 1 a 5 minutos. Qualquer exceção aqui (timeout, 5xx, 429...) sobe para o worker.
        var lookup = await councilValidation.LookupAsync(
            primary.CouncilNumber.Trim(),
            doctor.Person.FullName.Trim(),
            primary.CouncilState.Trim(),
            ct);

        switch (lookup.Status)
        {
            case CouncilLookupStatus.NotFound:
                return await RejectAsync(doctor,
                    "Não encontramos esse CRM no CFM. Verifique o número e o estado (UF) informados.",
                    now, name, email, ct);

            case CouncilLookupStatus.NameMismatch:
                return await RejectAsync(doctor,
                    "O nome informado não confere com o registrado no CFM para este CRM. " +
                    "Informe seu nome completo exatamente como consta no CFM.",
                    now, name, email, ct);
        }

        var crmRqes = lookup.Data!;

        if (!crmRqes.Situation)
        {
            return await RejectAsync(doctor,
                BuildNotRegularReason(lookup.Situation, crmRqes.Crms),
                now, name, email, ct);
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
                return await RejectAsync(doctor,
                    "Um dos seus registros profissionais já está vinculado a outra conta. Use a sua conta existente.",
                    now, name, email, ct);
            }

            var registration = new ProfessionalRegistration { DoctorId = doctor.Id };
            registration.SetRegistration(CouncilType.CRM, number, state);
            additional.Add(registration);
        }

        // O CFM usa o nome oficial ("CIRURGIA GERAL"); a tabela, o do profissional ("CIRURGIÃO GERAL").
        var rqes = crmRqes.Rqes
            .Select(TryParseRqe)
            .Where(r => r is not null)
            .Select(r => (Specialty: CfmSpecialtyNames.ToTableName(r!.Value.Specialty), r.Value.Code))
            .ToList();

        var found = await specialtyQueries.GetSpecialtiesIdsByNames(
            rqes.Select(r => r.Specialty).Distinct().ToList());
        var specialtiesMap = found
            .GroupBy(kv => CfmSpecialtyNames.Normalize(kv.Key))
            .ToDictionary(g => g.Key, g => g.First().Value);

        // Especialidade reconhecida pelo CFM que ainda não está na tabela: cria em vez de perder o RQE.
        // (Antes o médico ficava Pending esperando uma revisão manual que não existe.)
        var newSpecialties = new Dictionary<string, Specialty>();
        const bool needsSpecialtyReview = false;
        var rqeDoctors = new List<RqeDoctor>();

        foreach (var (specialty, code) in rqes)
        {
            var key = CfmSpecialtyNames.Normalize(specialty);
            RqeDoctor rqeDoctor;

            if (specialtiesMap.TryGetValue(key, out long specialtyId))
            {
                rqeDoctor = new RqeDoctor { SpecialtyId = specialtyId };
            }
            else
            {
                if (!newSpecialties.TryGetValue(key, out var created))
                {
                    created = new Specialty();
                    created.SetName(specialty);
                    newSpecialties[key] = created;
                    logger.LogInformation("Especialidade {Specialty} criada a partir do CFM para o médico {DoctorId}",
                        created.Name, doctor.Id);
                }

                rqeDoctor = new RqeDoctor { Specialty = created };
            }

            rqeDoctor.SetRqeCode(code);
            rqeDoctors.Add(rqeDoctor);
        }

        foreach (var registration in additional)
            doctor.ProfessionalRegistration.Add(registration);
        // Reenvio após correção: o médico pode já ter RQEs gravados; não duplicar a mesma especialidade.
        foreach (var rqeDoctor in rqeDoctors.Where(n => doctor.RqeDoctors.All(e => e.SpecialtyId != n.SpecialtyId)))
            doctor.RqeDoctors.Add(rqeDoctor);

        doctor.RegisterConclusiveVerification(
            needsSpecialtyReview ? DoctorStatus.Pending : DoctorStatus.Approved, now);

        await unit.CommitAsync(ct);


        await TryNotifyAsync(doctor.Id, () => emailDispatcher.SendDoctorVerificationApprovedAsync(email, name, needsSpecialtyReview, "http://localhost:5173/login"));

        return new RegistrationVerificationOutcome(needsSpecialtyReview
            ? RegistrationVerificationResult.PendingSpecialtyReview
            : RegistrationVerificationResult.Approved);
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

    private async Task<RegistrationVerificationOutcome> RejectAsync(
        Doctor doctor, string reason, DateTime now, string name, string email, CancellationToken ct)
    {
        doctor.RegisterRejection(reason, now);
        await unit.CommitAsync(ct);

        await TryNotifyAsync(doctor.Id, () => emailDispatcher.SendDoctorVerificationRejectedAsync(email, name,  reason, "http://localhost:5173/medico/conta/dados-profissionais"));

        return new RegistrationVerificationOutcome(RegistrationVerificationResult.Rejected, reason);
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

    // Um CRM "Transferido" é comum: o médico está ativo em outra UF. Nesse caso orientamos a usar o CRM atual.
    private static string BuildNotRegularReason(string? situation, IEnumerable<string> activeCrms)
    {
        var current = activeCrms.Select(c => c.Replace('-', '/')).ToList();

        if (string.Equals(situation, "Transferido", StringComparison.OrdinalIgnoreCase) && current.Count > 0)
            return $"Seu CRM informado foi transferido. Informe o CRM atual: {string.Join(", ", current)}.";

        var label = string.IsNullOrWhiteSpace(situation) ? "" : $" (situação no CFM: {situation})";
        return $"Seu registro não está regular no CFM{label}. Regularize sua situação e tente novamente.";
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