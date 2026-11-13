namespace Medora.Application.UseCases.ProfilePhotos;

/// <summary>
/// Confere que o arquivo é mesmo JPEG ou PNG e tira os metadados (EXIF com GPS do lugar da foto, modelo do
/// celular, data) antes de guardar: a foto de perfil não precisa deles (LGPD art. 6º, III, necessidade).
/// </summary>
public static class ImageMetadata
{
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // blocos do PNG que guardam texto, EXIF ou data; o resto (imagem, cor, transparência) fica
    private static readonly HashSet<string> PngMetadataChunks = ["eXIf", "tEXt", "zTXt", "iTXt", "tIME"];

    /// <summary>Tipo real do arquivo pelos primeiros bytes, ou nulo se não for JPEG nem PNG.</summary>
    public static string? DetectContentType(ReadOnlySpan<byte> data)
    {
        if (data.Length > 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            return Jpeg;

        if (data.Length > PngSignature.Length && data[..PngSignature.Length].SequenceEqual(PngSignature))
            return Png;

        return null;
    }

    public static byte[] Strip(byte[] data, string contentType) =>
        contentType switch
        {
            Jpeg => StripJpeg(data),
            Png => StripPng(data),
            _ => throw new ArgumentException("A foto precisa ser JPG ou PNG.")
        };

    private static byte[] StripJpeg(byte[] data)
    {
        using var output = new MemoryStream(data.Length);
        output.Write(data, 0, 2); // SOI

        var position = 2;

        while (position + 4 <= data.Length)
        {
            if (data[position] != 0xFF)
                throw new ArgumentException("Arquivo JPG inválido.");

            var marker = data[position + 1];

            // início da imagem comprimida: daqui em diante vai tudo como está
            if (marker == 0xDA)
            {
                output.Write(data, position, data.Length - position);
                return output.ToArray();
            }

            var length = (data[position + 2] << 8) | data[position + 3];
            var segmentEnd = position + 2 + length;

            if (length < 2 || segmentEnd > data.Length)
                throw new ArgumentException("Arquivo JPG inválido.");

            // APP1 a APP15 (EXIF, XMP, IPTC...) e comentários saem; APP0 (JFIF) e o resto ficam
            var isMetadata = marker is >= 0xE1 and <= 0xEF or 0xFE;

            if (!isMetadata)
                output.Write(data, position, segmentEnd - position);

            position = segmentEnd;
        }

        throw new ArgumentException("Arquivo JPG inválido.");
    }

    private static byte[] StripPng(byte[] data)
    {
        using var output = new MemoryStream(data.Length);
        output.Write(PngSignature);

        var position = PngSignature.Length;

        while (position + 12 <= data.Length)
        {
            var length = (data[position] << 24) | (data[position + 1] << 16) | (data[position + 2] << 8) | data[position + 3];
            var type = System.Text.Encoding.ASCII.GetString(data, position + 4, 4);
            var chunkEnd = position + 12 + length;

            if (length < 0 || chunkEnd > data.Length)
                throw new ArgumentException("Arquivo PNG inválido.");

            if (!PngMetadataChunks.Contains(type))
                output.Write(data, position, chunkEnd - position);

            position = chunkEnd;

            if (type == "IEND")
                return output.ToArray();
        }

        throw new ArgumentException("Arquivo PNG inválido.");
    }
}
