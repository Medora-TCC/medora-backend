using System.Text;
using Medora.Application.UseCases.ProfilePhotos;

namespace Medora.Api.Tests.UseCases;

public class ImageMetadataTests
{
    private static readonly byte[] Gps = Encoding.ASCII.GetBytes("Exif\0\0GPS-25.4284,-49.2733");

    private static byte[] Segment(byte marker, byte[] payload)
    {
        var length = payload.Length + 2;
        return [0xFF, marker, (byte)(length >> 8), (byte)length, .. payload];
    }

    private static byte[] Jpeg(params byte[][] segments) =>
        [0xFF, 0xD8, .. segments.SelectMany(s => s), 0xFF, 0xDA, 0x00, 0x02, 0x11, 0x22, 0xFF, 0xD9];

    private static byte[] PngChunk(string type, byte[] data)
    {
        var length = data.Length;
        return [(byte)(length >> 24), (byte)(length >> 16), (byte)(length >> 8), (byte)length,
            .. Encoding.ASCII.GetBytes(type), .. data, 0, 0, 0, 0];
    }

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [Fact]
    public void DetectContentType_UsesTheBytesNotTheName()
    {
        Assert.Equal(ImageMetadata.Jpeg, ImageMetadata.DetectContentType(Jpeg()));
        Assert.Equal(ImageMetadata.Png, ImageMetadata.DetectContentType([.. PngSignature, 0]));
        Assert.Null(ImageMetadata.DetectContentType(Encoding.ASCII.GetBytes("<svg onload=alert(1)>")));
    }

    [Fact]
    public void Strip_Jpeg_RemovesExifAndKeepsTheImage()
    {
        var jfif = Segment(0xE0, Encoding.ASCII.GetBytes("JFIF\0"));
        var exif = Segment(0xE1, Gps);
        var quantization = Segment(0xDB, [1, 2, 3]);

        var clean = ImageMetadata.Strip(Jpeg(jfif, exif, quantization), ImageMetadata.Jpeg);

        Assert.Equal(Jpeg(jfif, quantization), clean);
        Assert.DoesNotContain("GPS", Encoding.ASCII.GetString(clean));
    }

    [Fact]
    public void Strip_Jpeg_RejectsTruncatedFile()
    {
        byte[] broken = [0xFF, 0xD8, 0xFF, 0xE1, 0x10, 0x00, 0x01];

        Assert.Throws<ArgumentException>(() => ImageMetadata.Strip(broken, ImageMetadata.Jpeg));
    }

    [Fact]
    public void Strip_Png_RemovesTextAndExifChunks()
    {
        var header = PngChunk("IHDR", new byte[13]);
        var exif = PngChunk("eXIf", Gps);
        var text = PngChunk("tEXt", Encoding.ASCII.GetBytes("Author\0Fulano"));
        var image = PngChunk("IDAT", [9, 9, 9]);
        var end = PngChunk("IEND", []);

        var clean = ImageMetadata.Strip([.. PngSignature, .. header, .. exif, .. text, .. image, .. end], ImageMetadata.Png);

        Assert.Equal([.. PngSignature, .. header, .. image, .. end], clean);
    }
}
