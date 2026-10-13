using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Medora.Infrastructure.ExternalApis.Documenso;

public class DocumensoClient(HttpClient http, IOptions<DocumensoOptions> options) : IDocumensoClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly DocumensoOptions _options = options.Value;

    public async Task<string> CreateEnvelopeAsync(
        string fileName, byte[] pdf, string recipientName, string recipientEmail,
        string externalId, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            title = Path.GetFileNameWithoutExtension(fileName),
            type = "DOCUMENT",
            externalId,
            recipients = new[]
            {
                new
                {
                    email = recipientEmail,
                    name = recipientName,
                    role = "SIGNER",
                    fields = new[]
                    {
                        new { type = "SIGNATURE", page = 1, positionX = 10, positionY = 80, width = 30, height = 8 }
                    }
                }
            }
        }, Json);

        using var form = new MultipartFormDataContent();

        var payloadPart = new StringContent(payload, Encoding.UTF8, "application/json");
        payloadPart.Headers.ContentDisposition = Disposition("payload");
        form.Add(payloadPart);

        var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        file.Headers.ContentDisposition = Disposition("files", fileName);
        form.Add(file);

        using var request = Authorized(HttpMethod.Post, "/api/v2/envelope/create");
        request.Content = form;

        using var response = await Send(request, ct);
        using var document = await ReadJson(response, ct);

        return document.RootElement.GetProperty("id").ToString();
    }

    public async Task DistributeEnvelopeAsync(string envelopeId, CancellationToken ct)
    {
        using var request = Authorized(HttpMethod.Post, "/api/v2/envelope/distribute");
        request.Content = JsonContent.Create(new { envelopeId }, options: Json);

        using var response = await Send(request, ct);
        _ = response;
    }

    public async Task SignFieldWithTokenAsync(string token, long fieldId, string value, CancellationToken ct)
    {
        // Rota interna do tRPC: nao existe na REST v2 e nao tem promessa de
        // estabilidade entre versoes.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/trpc/field.signFieldWithToken")
        {
            Content = JsonContent.Create(
                new { json = new { token, fieldId, value, isBase64 = false } }, options: Json)
        };

        using var response = await Send(request, ct);
        _ = response;
    }

    public async Task CompleteWithTokenAsync(string token, long documentId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/trpc/recipient.completeDocumentWithToken")
        {
            Content = JsonContent.Create(new { json = new { token, documentId } }, options: Json)
        };

        using var response = await Send(request, ct);
        _ = response;
    }

    public async Task<DocumensoEnvelope> GetEnvelopeAsync(string envelopeId, CancellationToken ct)
    {
        using var request = Authorized(HttpMethod.Get, $"/api/v2/envelope/{envelopeId}");
        using var response = await Send(request, ct);
        using var document = await ReadJson(response, ct);

        var root = document.RootElement;

        return new DocumensoEnvelope(
            Id: root.GetProperty("id").ToString(),
            Status: root.TryGetProperty("status", out var status) ? status.GetString() ?? "" : "",
            RecipientToken: First(root, "recipients", "token")?.GetString(),
            FieldId: First(root, "fields", "id") is { } field ? field.GetInt64() : null,
            DocumentId: ParseSecondaryId(root),
            EnvelopeItemId: First(root, "envelopeItems", "id")?.GetString());
    }

    public async Task<byte[]> DownloadSignedAsync(string envelopeItemId, CancellationToken ct)
    {
        using var request = Authorized(HttpMethod.Get, $"/api/v2/envelope/item/{envelopeItemId}/download");
        using var response = await Send(request, ct);

        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private static JsonElement? First(JsonElement root, string arrayName, string property)
    {
        if (!root.TryGetProperty(arrayName, out var array) || array.ValueKind != JsonValueKind.Array)
            return null;

        foreach (var item in array.EnumerateArray())
            if (item.TryGetProperty(property, out var value))
                return value;

        return null;
    }

    private static long? ParseSecondaryId(JsonElement root)
    {
        if (!root.TryGetProperty("secondaryId", out var secondary))
            return null;

        var text = secondary.GetString();
        var suffix = text?[(text.LastIndexOf('_') + 1)..];

        return long.TryParse(suffix, out var id) ? id : null;
    }

    private HttpRequestMessage Authorized(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.TryAddWithoutValidation("Authorization", _options.ApiKey);
        return request;
    }

    private async Task<HttpResponseMessage> Send(HttpRequestMessage request, CancellationToken ct)
    {
        var response = await http.SendAsync(request, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            response.Dispose();

            throw new HttpRequestException(
                $"O Documenso respondeu {(int)response.StatusCode} para {request.RequestUri}: {body}");
        }

        return response;
    }

    private static async Task<JsonDocument> ReadJson(HttpResponseMessage response, CancellationToken ct) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));

    private static System.Net.Http.Headers.ContentDispositionHeaderValue Disposition(
        string name, string? fileName = null) =>
        new("form-data")
        {
            Name = $"\"{name}\"",
            FileName = fileName is null ? null : $"\"{fileName}\""
        };

}
