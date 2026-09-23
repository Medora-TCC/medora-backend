using Medora.Application.Interfaces.ExternalApis;

namespace Medora.Infrastructure.ExternalApis.Documenso;

/// <summary>
/// Diz se Documenso tá Healthy.
/// </summary>
public class DocumensoCircuitState : ISignatureServiceHealth
{
    private int _state = (int)SignatureServiceState.Healthy;

    public SignatureServiceState Current => (SignatureServiceState)Volatile.Read(ref _state);

    public void Set(SignatureServiceState state) => Volatile.Write(ref _state, (int)state);
}
