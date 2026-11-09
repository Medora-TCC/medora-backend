using System.Net;
using System.Net.Http.Json;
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

    public async Task<CrmRqeResponse?> ValidateCrmAndRqeAsync(
        string inscription,
        string name,
        string uf,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = configuration["InfoSimples:BaseUrl"]
                      ?? throw new InvalidOperationException("InfoSimples:BaseUrl não configurado.");
        var token = configuration["InfoSimples:Token"]
                    ?? throw new InvalidOperationException("InfoSimples:Token não configurado.");

        var url = $"{baseUrl}?token={Uri.EscapeDataString(token)}" +
                  $"&inscricao={Uri.EscapeDataString(inscription)}" +
                  $"&uf={Uri.EscapeDataString(uf)}";

        using var response = await httpClient.GetAsync(url, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        var apiResponse = await response.Content
            .ReadFromJsonAsync<CfmApiResponse>(JsonOptions, cancellationToken);

        var data = apiResponse?.Data?.FirstOrDefault();

        return data is null ? null : TreatedJsonCrmRqe(data);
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

        var crms = (data.OthersInscriptions ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var isValid = string.Equals(data.Situation, "Regular", StringComparison.OrdinalIgnoreCase);

        return new CrmRqeResponse(crms, rqes, isValid);
    }
    
    private static readonly Regex RqeRegex =
        new(@"^(?<nome>.*?)\s*-\s*RQE\s*N[º°o]\.?\s*:?\s*(?<rqe>\w+)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
}