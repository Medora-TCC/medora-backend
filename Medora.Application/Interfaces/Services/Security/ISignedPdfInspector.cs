using Medora.Application.Dtos.Signatures;

namespace Medora.Application.Interfaces.Services.Security;

public interface ISignedPdfInspector
{
    SignedPdfReport Inspect(byte[] signedPdf);
}
