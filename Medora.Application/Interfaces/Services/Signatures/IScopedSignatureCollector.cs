namespace Medora.Application.Interfaces.Services.Signatures;

public interface IScopedSignatureCollector
{
    Task<bool> CollectAsync(long documentSignatureId, CancellationToken cancellationToken);
}
