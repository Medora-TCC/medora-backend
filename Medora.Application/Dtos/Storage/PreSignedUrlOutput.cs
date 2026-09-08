namespace Medora.Application.Dtos.Storage;

public record PreSignedUrlOutput(
    string FileId,
    string DownloadUrl,
    DateTime ExpiresAt
);