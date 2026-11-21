namespace Medora.Application.UseCases.Admin.Jobs;

/// <param name="RequestId">Correlação do pedido; aparece no log do worker em todos os eventos deste disparo.</param>
/// <param name="JobNames">Jobs que o Worker vai rodar.</param>
public record JobTriggerResponse(Guid RequestId, IReadOnlyList<string> JobNames, DateTime RequestedAt);
