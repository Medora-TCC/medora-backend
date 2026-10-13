using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Medora.Api.Contracts;
using Medora.Application.UseCases.Signatures.CollectSignature;
using Medora.Infrastructure.ExternalApis.Documenso;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Medora.Api.Controllers;

[ApiController]
[AllowAnonymous]
[RequireHttps]
[Route("webhooks/documenso")]
public class DocumensoWebhookController( IOptions<DocumensoOptions> options, CollectSignatureUseCase collect, ILogger<DocumensoWebhookController> logger) : ControllerBase
{
    private const string SecretHeader = "X-Documenso-Secret";
    private const string CompletionEvent = "DOCUMENT_COMPLETED";

    private static readonly TimeSpan CollectionBudget = TimeSpan.FromMinutes(2);

    private static readonly JsonSerializerOptions PayloadJson = new(JsonSerializerDefaults.Web);

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        if (!SecretMatches())
        {
            logger.LogWarning("Webhook do Documenso recebido com segredo inválido.");
            return Unauthorized();
        }

        var payload = await ReadPayloadAsync(cancellationToken);

        if (payload is null)
            return NoContent();

        if (!string.Equals(payload.Event, CompletionEvent, StringComparison.OrdinalIgnoreCase))
            return NoContent();

        var idempotencyKey = payload.Payload?.ExternalId;

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            logger.LogWarning("Webhook de conclusão sem externalId — nada a correlacionar.");
            return NoContent();
        }

        using var budget = new CancellationTokenSource(CollectionBudget);

        var collected = await collect.ExecuteByIdempotencyKeyAsync(idempotencyKey, budget.Token);

        if (!collected)
            logger.LogInformation(
                "Webhook não resultou em coleta para a chave {IdempotencyKey}; " +
                "a reconciliação cobre o caso.", idempotencyKey);

        return NoContent();
    }

    private async Task<DocumensoWebhookPayload?> ReadPayloadAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<DocumensoWebhookPayload>(
                Request.Body, PayloadJson, cancellationToken);
        }
        catch (Exception exception) when (exception is JsonException or BadHttpRequestException)
        {
            logger.LogWarning("Webhook do Documenso com corpo ilegível; descartado sem ação.");
            return null;
        }
    }

    private bool SecretMatches()
    {
        var expected = options.Value.WebhookSecret;

        if (string.IsNullOrEmpty(expected))
            return false;

        if (!Request.Headers.TryGetValue(SecretHeader, out var received))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(received.ToString()));
    }
}
