using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using Medora.Application.Dtos.Signatures;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Infrastructure.Security;

/// <summary>
/// Extrai de um PDF assinado apenas o que o certificado embutido de fato afirma.
/// </summary>
public class SignedPdfInspector : ISignedPdfInspector
{
    public SignedPdfReport Inspect(byte[] signedPdf)
    {
        if (!PdfSignatureExtractor.TryExtract(signedPdf, out var cmsBytes, out var subFilter))
            return SignedPdfReport.Unsigned();

        var cms = new SignedCms();

        try
        {
            cms.Decode(cmsBytes);
        }
        catch (CryptographicException)
        {
            return SignedPdfReport.Unsigned();
        }

        var signer = cms.SignerInfos.Count > 0 ? cms.SignerInfos[0] : null;
        var certificate = signer?.Certificate;

        if (certificate is null)
            return SignedPdfReport.Unsigned() with { HasSignature = true, SubFilter = subFilter };

        var attributes = IcpBrasilSanParser.Parse(certificate);
        var (hasTimestamp, timestampAt) = ReadTimestamp(signer!);

        return new SignedPdfReport(
            HasSignature: true,
            SubFilter: subFilter,
            SignerSubject: certificate.Subject,
            IssuerSubject: certificate.Issuer,
            ChainSubjects: cms.Certificates.Cast<X509Certificate2>().Select(c => c.Subject).ToList(),
            Cpf: attributes.Cpf,
            Cnpj: attributes.Cnpj,
            CouncilNumber: attributes.CouncilNumber,
            CouncilState: attributes.CouncilState,
            Rqe: attributes.Rqe,
            HasTimestamp: hasTimestamp,
            TimestampAt: timestampAt);
    }

    /// <summary>
    /// O carimbo RFC 3161 vem como atributo não assinado do <c>SignerInfo</c>
    /// (OID 1.2.840.113549.1.9.16.2.14), contendo um CMS cujo conteúdo é um TSTInfo.
    /// </summary>
    private static (bool HasTimestamp, DateTimeOffset? At) ReadTimestamp(SignerInfo signer)
    {
        foreach (var attribute in signer.UnsignedAttributes)
        {
            if (attribute.Oid?.Value != IcpBrasilOids.SignatureTimeStampToken)
                continue;

            if (attribute.Values.Count == 0)
                return (true, null);

            try
            {
                var decoded = Rfc3161TimestampToken.TryDecode(
                    attribute.Values[0].RawData, out var token, out _)
                    ? token
                    : null;

                return (true, decoded?.TokenInfo.Timestamp);
            }
            catch (CryptographicException)
            {
                return (true, null);
            }
            catch (AsnContentException)
            {
                return (true, null);
            }
        }

        return (false, null);
    }
}
