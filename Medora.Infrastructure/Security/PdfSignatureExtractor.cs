using System.Formats.Asn1;
using System.Text;

namespace Medora.Infrastructure.Security;

public static class PdfSignatureExtractor
{
    // O PDF que volta do Documenso tem DUAS assinaturas, não uma. 
    // A primeira é a do médico (/Type /Sig, CAdES). A segunda é um carimbo
    // de tempo avulso (/Type /DocTimeStamp, SubFilter ETSI.RFC3161) que o Documenso
    // grava depois e que NÃO carrega o certificado do médico -- o certificado ali
    // dentro é o da autoridade que carimbou.
    //
    // A primeira versão pegava "o último /ByteRange", mas carimbo que interessa vive 
    // DENTRO do CAdES, como atributo não assinado -- quem lê é SignedPdfInspector.ReadTimestamp.
    private const string TimestampOnlySubFilter = "ETSI.RFC3161";

    public static bool TryExtract(byte[] pdf, out byte[] cms, out string? subFilter)
    {
        cms = [];
        subFilter = null;

        if (pdf is null || pdf.Length < 8)
            return false;

        var text = Encoding.Latin1.GetString(pdf);

        var byteRangeAt = FindSignatureByteRange(text);
        if (byteRangeAt < 0)
            return false;

        subFilter = ReadSubFilterBefore(text, byteRangeAt);

        var contentsAt = text.IndexOf("/Contents", byteRangeAt, StringComparison.Ordinal);
        if (contentsAt < 0)
            return false;

        var open = text.IndexOf('<', contentsAt);
        var close = text.IndexOf('>', open + 1);
        if (open < 0 || close < 0 || close <= open + 1)
            return false;

        var hex = text[(open + 1)..close].Trim();

        // Sim, tem zero sobrando no fim do /Contents. É tipo enchimento: o PDF reserva o
        // espaço antes de saber o tamanho da assinatura e completa com 0x00.
        if (hex.Length % 2 != 0)
            hex = hex[..^1];

        if (hex.Length == 0)
            return false;

        byte[] padded;
        try
        {
            padded = Convert.FromHexString(hex);
        }
        catch (FormatException)
        {
            return false;
        }

        try
        {
            AsnDecoder.ReadEncodedValue(
                padded, AsnEncodingRules.DER, out _, out _, out var bytesConsumed);

            cms = padded[..bytesConsumed];
        }
        catch (AsnContentException)
        {
            return false;
        }

        return cms.Length > 0;
    }

    private static int FindSignatureByteRange(string text)
    {
        var at = 0;
        while (true)
        {
            var found = text.IndexOf("/ByteRange", at, StringComparison.Ordinal);
            if (found < 0)
                return -1;

            if (ReadSubFilterBefore(text, found) != TimestampOnlySubFilter)
                return found;

            at = found + "/ByteRange".Length;
        }
    }

    private static string? ReadSubFilterBefore(string text, int position)
    {
        var at = text.LastIndexOf("/SubFilter", position, StringComparison.Ordinal);
        if (at < 0)
            return null;

        var start = text.IndexOf('/', at + "/SubFilter".Length);
        if (start < 0)
            return null;

        var end = start + 1;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] is '.' or '_' or '-'))
            end++;

        return text[(start + 1)..end];
    }
}
