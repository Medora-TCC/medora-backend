namespace Medora.Api.Contracts;

public record DocumensoWebhookPayload(string? Event, DocumensoWebhookEnvelope? Payload);

public record DocumensoWebhookEnvelope(string? ExternalId, string? Status);
