namespace Medora.Application.Messages;

public static class SignatureQueues
{
    public const string Sign = "signature_queue";
    public const string SignDlx = "signature_dlx";
    public const string SignDlq = "signature_dlq";
}

public record SignDocumentMessage(long DocumentSignatureId);
