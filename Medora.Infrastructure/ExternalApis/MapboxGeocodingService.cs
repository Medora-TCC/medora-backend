using System.Net;
using System.Text.Json;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.ExternalApis;
using Microsoft.Extensions.Configuration;

namespace Medora.Infrastructure.ExternalApis;

public sealed class MapboxGeocodingService(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration) : IGeocodingService
{
    private const string HttpClientName = "MapboxGeocoding";

    public async Task<GeocodingResult?> GeocodeAsync(
        GeocodingAddress address,
        CancellationToken cancellationToken = default)
    {
        var accessToken = configuration["Mapbox:AccessToken"];
        if (string.IsNullOrWhiteSpace(accessToken))
            throw new GeocodingUnavailableException("Token do Mapbox não encontrado.");

        var searchText = string.Join(", ", new[]
        {
            address.Street,
            address.Number,
            address.Neighborhood,
            address.City,
            address.State,
            address.PostalCode,
            address.Complement
        }.Where(value => !string.IsNullOrWhiteSpace(value)));

        var encodedSearchText = Uri.EscapeDataString(searchText);
        var requestUri = $"geocoding/v5/mapbox.places/{encodedSearchText}.json?access_token={Uri.EscapeDataString(accessToken)}&limit=1";
        var client = httpClientFactory.CreateClient(HttpClientName);

        using var response = await client.GetAsync(requestUri, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"A API de geocodificação do Mapbox retornou o status {(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        try
        {
            await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(contentStream, cancellationToken: cancellationToken);

            if (!document.RootElement.TryGetProperty("features", out var features)
                || features.ValueKind != JsonValueKind.Array
                || features.GetArrayLength() == 0)
            {
                return null;
            }

            var firstFeature = features[0];
            if (!firstFeature.TryGetProperty("center", out var center)
                || center.ValueKind != JsonValueKind.Array
                || center.GetArrayLength() < 2
                || !center[0].TryGetDouble(out var longitude)
                || !center[1].TryGetDouble(out var latitude))
            {
                throw new HttpRequestException("A resposta da API do Mapbox não contém coordenadas válidas.");
            }

            return new GeocodingResult(latitude, longitude);
        }
        catch (JsonException exception)
        {
            throw new HttpRequestException("A resposta da API do Mapbox é inválida.", exception);
        }
    }
}
