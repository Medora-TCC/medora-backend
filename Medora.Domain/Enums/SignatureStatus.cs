namespace Medora.Domain.Enums;

public enum SignatureStatus
{
    /// <summary>Rascunho, ainda não tem assinatura a ser gerada.</summary>
    NotApplicable,

    /// <summary>Conteúdo congelado e PDF gerado; aguardando submissão ao serviço de assinatura.</summary>
    Pending,

    Submitted,

    Signed,

    Failed,

    /// <summary>Modo manual: PDF congelado, aguardando o médico clicar em Assinar.</summary>
    AwaitingDoctor
}
