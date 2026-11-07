namespace Medora.Domain.Enums;

public enum SigningMode
{
    /// <summary>O documento é enfileirado para assinatura assim que congelado.</summary>
    Automatic,

    /// <summary>O documento só é enfileirado depois que o médico autoriza a assinatura.</summary>
    Manual
}
