using System.Formats.Asn1;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Medora.Infrastructure.Security;

public sealed record IcpBrasilAttributes(
    string? Cpf,
    string? Cnpj,
    string? CouncilNumber,
    string? CouncilState,
    string? Rqe);

/// <summary>
/// .NET consegue ler os campos normais do SAN (e-mail, domínio, IP). Agora, os campos brasileiros (CPF, CRM, UF, RQE), que
/// ficam no otherName, a gente precisa abrir na mão.
/// </summary>
public static class IcpBrasilSanParser
{
    private const string SubjectAltNameOid = "2.5.29.17";

    public static IcpBrasilAttributes Parse(X509Certificate2 certificate)
    {
        var values = ReadOtherNames(certificate);

        values.TryGetValue(IcpBrasilOids.PessoaFisica, out var pessoaFisica);
        values.TryGetValue(IcpBrasilOids.PessoaJuridicaCnpj, out var cnpj);
        values.TryGetValue(IcpBrasilOids.RegistroProfissional, out var councilNumber);
        values.TryGetValue(IcpBrasilOids.UfRegistro, out var councilState);
        values.TryGetValue(IcpBrasilOids.Especialidade, out var rqe);

        return new IcpBrasilAttributes(
            // SAN primeiro; serialNumber do DN como fallback (prazo de 2028).
            Cpf: pessoaFisica is null ? CpfFromSubject(certificate) : ExtractCpf(pessoaFisica),
            Cnpj: NullIfBlank(cnpj),
            CouncilNumber: NullIfBlank(councilNumber),
            CouncilState: NullIfBlank(councilState),
            Rqe: NullIfBlank(rqe));
    }

    private static Dictionary<string, string> ReadOtherNames(X509Certificate2 certificate)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);

        var extension = certificate.Extensions.FirstOrDefault(e => e.Oid?.Value == SubjectAltNameOid);

        if (extension is null)
            return result;

        try
        {
            var names = new AsnReader(extension.RawData, AsnEncodingRules.DER).ReadSequence();

            while (names.HasData)
            {
                var tag = names.PeekTag();

                if (tag.TagClass != TagClass.ContextSpecific || tag.TagValue != 0)
                {
                    names.ReadEncodedValue();
                    continue;
                }

                var otherName = names.ReadSequence(new Asn1Tag(TagClass.ContextSpecific, 0));
                var oid = otherName.ReadObjectIdentifier();
                var wrapper = otherName.ReadSequence(new Asn1Tag(TagClass.ContextSpecific, 0));

                result[oid] = ReadAnyString(wrapper);
            }
        }
        catch (AsnContentException)
        {
            // Certificado com SAN malformado: devolve o que conseguiu ler.
        }

        return result;
    }

    private static string ReadAnyString(AsnReader reader)
    {
        var tag = reader.PeekTag();

        if (tag.TagClass == TagClass.Universal)
        {
            var universal = (UniversalTagNumber)tag.TagValue;

            if (universal is UniversalTagNumber.PrintableString
                          or UniversalTagNumber.UTF8String
                          or UniversalTagNumber.IA5String
                          or UniversalTagNumber.T61String)
            {
                return reader.ReadCharacterString(universal);
            }

            if (universal == UniversalTagNumber.OctetString)
                return Encoding.UTF8.GetString(reader.ReadOctetString());
        }

        return Encoding.UTF8.GetString(reader.ReadEncodedValue().ToArray());
    }

    /// <summary>
    /// O conteúdo do OID de pessoa física é a concatenação de campos de largura fixa.
    /// Larguras conforme <see cref="IcpBrasilOids.PessoaFisicaLayout"/>.
    /// </summary>
    private static string? ExtractCpf(string? pessoaFisica)
    {
        if (string.IsNullOrWhiteSpace(pessoaFisica))
            return null;

        const int offset = IcpBrasilOids.PessoaFisicaLayout.CpfOffset;
        const int length = IcpBrasilOids.PessoaFisicaLayout.CpfLength;

        if (pessoaFisica.Length < offset + length)
            return null;

        var cpf = pessoaFisica.Substring(offset, length);

        return cpf.All(char.IsDigit) ? cpf : null;
    }

    /// <summary>
    /// <!-- spike --> Queda para o <c>serialNumber</c> (OID 2.5.4.5) do DN do
    /// titular quando o otherName de pessoa física não estiver presente. Ver a
    /// nota de prazo em <see cref="IcpBrasilOids.SerialNumber"/>: sem isto, um
    /// certificado emitido após 2028 seria lido como "sem CPF", que é
    /// exatamente a conclusão errada.
    /// </summary>
    private static string? CpfFromSubject(X509Certificate2 certificate)
    {
        var valor = certificate.SubjectName
            .EnumerateRelativeDistinguishedNames()
            .FirstOrDefault(rdn => rdn.GetSingleElementType().Value == IcpBrasilOids.SerialNumber)
            ?.GetSingleElementValue();

        if (string.IsNullOrWhiteSpace(valor))
            return null;

        var digitos = new string(valor.Where(char.IsDigit).ToArray());

        return digitos.Length == IcpBrasilOids.PessoaFisicaLayout.CpfLength ? digitos : null;
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
