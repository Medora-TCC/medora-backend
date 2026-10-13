namespace Medora.Application.Interfaces.ExternalApis;

public interface IGeocodingService
{
    Task<GeocodingResult?> GeocodeAsync(
        GeocodingAddress address,
        CancellationToken cancellationToken = default);
}
