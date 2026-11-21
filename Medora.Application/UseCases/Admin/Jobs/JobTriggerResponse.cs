namespace Medora.Application.UseCases.Admin.Jobs;

/// <param name="RequestId">Id da mensagem enviada ao Worker; aparece como correlação no log do worker.</param>
public record JobTriggerResponse(Guid RequestId, string JobName, DateTime RequestedAt);
