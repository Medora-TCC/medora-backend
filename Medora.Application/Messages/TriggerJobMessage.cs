namespace Medora.Application.Messages;

/// <summary>
/// Pedido para o Worker rodar um job do Quartz fora do horário agendado.
/// </summary>
/// <param name="CorrelationId">Igual em todos os jobs de um mesmo clique; vira a correlação no log do worker.</param>
/// <param name="JobName">Um dos nomes de <see cref="WorkerJobs"/>.</param>
/// <param name="Force">Quando verdadeiro, o job ignora as janelas de espera que usa no agendamento.</param>
/// <param name="RequestedBy">Usuário que pediu a execução.</param>
public record TriggerJobMessage(
    Guid MessageId,
    Guid CorrelationId,
    string JobName,
    bool Force,
    Guid RequestedBy,
    DateTime RequestedAt);

/// <summary>
/// Jobs que podem ser disparados pela API. O nome é o mesmo da JobKey registrada no Worker.
/// </summary>
public static class WorkerJobs
{
    /// <summary>Reverificação dos médicos já verificados (vencidos há 30 dias ou pendentes travados).</summary>
    public const string EnqueueExpiredVerifications = "EnqueueExpiredVerificationsJob";

    /// <summary>Primeira verificação dos cadastros novos (AwaitingFirstVerification).</summary>
    public const string EnqueuePendingRegistrations = "EnqueuePendingRegistrationsJob";

    /// <summary>Chave do JobDataMap que liga o modo "sem esperar" no job.</summary>
    public const string ForceKey = "Force";

    /// <summary>Chave do JobDataMap com o usuário que pediu a execução manual.</summary>
    public const string RequestedByKey = "RequestedBy";

    /// <summary>Chave do JobDataMap com a correlação do pedido, gravada no log do worker.</summary>
    public const string CorrelationIdKey = "CorrelationId";

    public static readonly IReadOnlySet<string> All = new HashSet<string>
    {
        EnqueueExpiredVerifications,
        EnqueuePendingRegistrations
    };
}
