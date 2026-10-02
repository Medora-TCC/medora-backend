namespace Medora.Application.Interfaces.ExternalApis;

public enum SignatureServiceState
{
    Healthy,
    Degraded,
    Unavailable
}

public interface ISignatureServiceHealth
{
    SignatureServiceState Current { get; }
}
