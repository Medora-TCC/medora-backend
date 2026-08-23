using Medora.Domain.Enums;

namespace Medora.Application.Dtos.Storage;

public record UploadFileInput(
    Stream FileStream,
    string BucketName,
    string OriginalFileName,
    string ContentType
);