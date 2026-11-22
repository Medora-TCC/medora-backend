using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.UseCases.Doctors.Register.CrmRqeData;
using Microsoft.Extensions.Configuration;

namespace Medora.Infrastructure.ExternalApis;

public class CouncilValidationService(
    HttpClient httpClient,
    IConfiguration configuration
) : ICouncilValidationService
{
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // Códigos do campo "code" da resposta (documentação da API de consultas da Infosimples).
    private const int SuccessCode = 200;
    private const int NoDataCode = 612;

    // Mantido para quem só precisa do dado (ex.: reverificação periódica): nulo = não confirmado.
    public async Task<CrmRqeResponse?> ValidateCrmAndRqeAsync(
        string inscription,
        string name,
        string uf,
        CancellationToken cancellationToken = default)
        => (await LookupAsync(inscription, name, uf, cancellationToken)).Data;

    // Distingue "CRM não existe" de "CRM existe, mas o nome não confere".
    public async Task<CouncilLookupResult> LookupAsync(
        string inscription,
        string name,
        string uf,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = configuration["InfoSimples:BaseUrl"]
                      ?? throw new InvalidOperationException("InfoSimples:BaseUrl não configurado.");
        var token = configuration["InfoSimples:Token"]
                    ?? throw new InvalidOperationException("InfoSimples:Token não configurado.");

        // Tempo que a Infosimples espera pela fonte; precisa ser MENOR que o timeout por tentativa do
        // HttpClient (InfoSimples:AttemptTimeoutSeconds, padrão 360), senão o retry é cobrado de novo.
        var remoteTimeout = configuration.GetValue("InfoSimples:RemoteTimeoutSeconds", 300);

        // POST (como na documentação): o token não aparece na URL, logo não vai para o log do HttpClient.
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["token"] = token,
            ["inscricao"] = inscription,
            ["uf"] = uf,
            ["timeout"] = remoteTimeout.ToString(CultureInfo.InvariantCulture)
        });

        using var response = await httpClient.PostAsync(baseUrl, content, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return new CouncilLookupResult(CouncilLookupStatus.NotFound);

        response.EnsureSuccessStatusCode();

        var apiResponse = await response.Content
            .ReadFromJsonAsync<CfmApiResponse>(JsonOptions, cancellationToken);

        // A Infosimples responde HTTP 200 até quando a consulta falha; o resultado vem no "code".
        // 612 = a fonte não retornou dados (CRM não existe). Os outros (605 timeout, 615 fonte fora do ar,
        // 618 sobrecarga...) não dizem nada sobre o médico: sobem como falha transitória e o worker
        // agenda nova tentativa, em vez de recusar o cadastro.
        if (apiResponse?.Code == NoDataCode)
            return new CouncilLookupResult(CouncilLookupStatus.NotFound);

        if (apiResponse is null || apiResponse.Code != SuccessCode)
            throw new HttpRequestException($"Infosimples respondeu o código {apiResponse?.Code} na consulta ao CFM.");

        // Só aceita o registro que realmente é do médico: mesma inscrição e mesmo nome.
        // Antes pegava o primeiro resultado sem conferir nada (aprovava o CRM de outra pessoa).
        var sameInscription = (apiResponse?.Data ?? [])
            .Where(d => SameInscription(d.Inscription, inscription))
            .ToList();

        if (sameInscription.Count == 0)
            return new CouncilLookupResult(CouncilLookupStatus.NotFound);

        var match = sameInscription.FirstOrDefault(d => SameName(d.Name, name));

        return match is null
            ? new CouncilLookupResult(CouncilLookupStatus.NameMismatch)
            : new CouncilLookupResult(CouncilLookupStatus.Found, TreatedJsonCrmRqe(match), match.Situation);
    }

    private static CrmRqeResponse TreatedJsonCrmRqe(CfmDoctorData data)
    {
        var rqes = (data.Specialties ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .SelectMany(s => s!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(s =>
            {
                var m = RqeRegex.Match(s);
                return m.Success ? $"{m.Groups["nome"].Value};{m.Groups["rqe"].Value}" : s;
            })
            .ToList();

        // O CFM devolve "MS/9367 (Cancelado), MT/10536 (Regular)". Só as inscrições Regular interessam;
        // a saída é normalizada para "UF-número", formato que o use case lê.
        var crms = (data.OthersInscriptions ?? string.Empty)
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(entry => OtherInscriptionRegex.Match(entry))
            .Where(m => m.Success &&
                        string.Equals(m.Groups["status"].Value.Trim(), "Regular", StringComparison.OrdinalIgnoreCase))
            .Select(m => $"{m.Groups["uf"].Value.ToUpperInvariant()}-{m.Groups["num"].Value}")
            .ToList();

        var isValid = string.Equals(data.Situation, "Regular", StringComparison.OrdinalIgnoreCase);

        return new CrmRqeResponse(crms, rqes, isValid);
    }

    private static readonly Regex OtherInscriptionRegex =
        new(@"^(?<uf>[A-Za-z]{2})\s*[/-]\s*(?<num>\w+)\s*\((?<status>[^)]+)\)\s*$", RegexOptions.Compiled);

    // O CFM real escreve "CIRURGIA GERAL - RQE N.: 15967"; aceita também "Nº", "N°" e "No".
    private static readonly Regex RqeRegex =
        new(@"^(?<nome>.*?)\s*-\s*RQE\s*N\s*[º°o.]?\s*\.?\s*:?\s*(?<rqe>\w+)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // ---- Conferência de identidade ----

    private static bool SameInscription(string? a, string? b) =>
        Digits(a).TrimStart('0') == Digits(b).TrimStart('0');

    private static string Digits(string? s) => new((s ?? "").Where(char.IsDigit).ToArray());

    private static readonly HashSet<string> NameParticles = ["DE", "DA", "DO", "DAS", "DOS", "E"];

    // Sem acento, caixa alta, só letras, sem partículas (de/da/do...) e sem espaços repetidos.
    private static string NormalizeName(string? s)
    {
        var chars = (s ?? "").Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsLetter(c) ? char.ToUpperInvariant(c) : ' ')
            .ToArray();

        return string.Join(' ', new string(chars)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !NameParticles.Contains(p)));
    }

    private static bool SameName(string? a, string? b)
    {
        var na = NormalizeName(a);
        return na.Length > 0 && na == NormalizeName(b);
    }
}