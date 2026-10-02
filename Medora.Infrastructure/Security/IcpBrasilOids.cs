namespace Medora.Infrastructure.Security;

/// <summary>
/// OIDs da ICP-Brasil usados pelos documentos clínicos.
///
/// <para>
/// <b>Anexos I e II</b> — SBIS, <i>Especificações Técnicas para Exportação de Documentos
/// Assinados Digitalmente</i>, versão 1.0, 18/11/2020.
/// Anexo I: "OID para profissionais (médicos e farmacêuticos)".
/// Anexo II: "OID para documentos digitais em saúde".
/// <see href="https://sbis.org.br/certificacao/v5.2/Especificacoes_Exportacao_Documentos_Assinados_Digitalmente_v1-0.pdf">
/// sbis.org.br/certificacao/v5.2/Especificacoes_Exportacao_Documentos_Assinados_Digitalmente_v1-0.pdf</see>
/// </para>
///
/// <para>
/// <b>Identificação do titular</b> — ITI, <i>DOC-ICP-04: Requisitos Mínimos para as Políticas
/// de Certificado na ICP-Brasil</i>, versão 8.3 (compilada da Resolução CG ICP-Brasil nº 179).
/// O layout do <c>otherName</c> de pessoa física e a nota de obrigatoriedade com restrição
/// estão no item 8.5, "Subject Alternative Name".
/// <see href="https://www.gov.br/iti/pt-br/assuntos/legislacao/resolucoes/resolucoes-old/Resolucao179_DOCICP04_8.3_compilada.pdf">
/// gov.br/iti/.../Resolucao179_DOCICP04_8.3_compilada.pdf</see>
/// </para>
///
/// <para>
/// <b>Carimbo de tempo</b> — RFC 3161, <i>Internet X.509 PKI Time-Stamp Protocol (TSP)</i>,
/// Apêndice A, que define <c>id-aa-timeStampToken</c>.
/// <see href="https://www.rfc-editor.org/rfc/rfc3161.txt">rfc-editor.org/rfc/rfc3161</see>
/// </para>
/// </summary>
public static class IcpBrasilOids
{
    /// <summary>DOC-ICP-04 — otherName de pessoa física: nascimento, CPF, NIS e RG concatenados.</summary>
    public const string PessoaFisica = "2.16.76.1.3.1";

    /// <summary>DOC-ICP-04 — CNPJ da pessoa jurídica.</summary>
    public const string PessoaJuridicaCnpj = "2.16.76.1.3.3";

    /// <summary>Anexo I — Conselho Federal de Medicina.</summary>
    public const string ConselhoFederalMedicina = "2.16.76.1.4.2.2";

    /// <summary>Anexo I — número de registro profissional (CRM).</summary>
    public const string RegistroProfissional = "2.16.76.1.4.2.2.1";

    /// <summary>Anexo I — UF de registro profissional.</summary>
    public const string UfRegistro = "2.16.76.1.4.2.2.2";

    /// <summary>Anexo I — especialidade (RQE).</summary>
    public const string Especialidade = "2.16.76.1.4.2.2.3";

    /// <summary>Anexo II — prescrição de medicamento.</summary>
    public const string DocumentoPrescricao = "2.16.76.1.12.1.1";

    /// <summary>Anexo II — atestado médico.</summary>
    public const string DocumentoAtestado = "2.16.76.1.12.1.2";

    /// <summary>Anexo II — registro de atendimento clínico (prontuário).</summary>
    public const string DocumentoRegistroClinico = "2.16.76.1.12.1.6";

    /// <summary>RFC 3161 — atributo não assinado que carrega o carimbo de tempo.</summary>
    public const string SignatureTimeStampToken = "1.2.840.113549.1.9.16.2.14";

    /// <summary>
    /// X.520 <c>serialNumber</c>, um campo do DN (a linha principal de identificação do
    /// certificado). Apesar do nome, NÃO é o número de série do certificado: na ICP-Brasil
    /// este campo guarda o CPF do titular.
    ///
    /// Basicamente, o CPF está trocando de lugar dentro do certificado (aindo do
    /// <see cref="PessoaFisica"/>, no SAN, e passa para cá). Até 31/12/2028 os dois trazem
    /// o dado; depois disso o antigo fica opcional, então certificado emitido a partir de
    /// 2029 pode não trazê-lo. Por isso o parser tenta o SAN primeiro e cai para este
    /// atributo (ver DOC-ICP-04 v8.3, item 8.5, no resumo da classe).
    /// </summary>
    public const string SerialNumber = "2.5.4.5";

    /// <summary>
    /// Larguras dos campos concatenados dentro de <see cref="PessoaFisica"/>,
    /// </summary>
    public static class PessoaFisicaLayout
    {
        public const int DataNascimentoLength = 8; // DDMMAAAA
        public const int CpfOffset = 8;
        public const int CpfLength = 11;
    }
}
