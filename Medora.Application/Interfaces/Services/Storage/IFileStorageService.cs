using Medora.Application.Dtos.Storage;

namespace Medora.Application.Interfaces.Services.Storage;

public interface IFileStorageService
{
    Task<string> UploadFileAsync(UploadFileInput input);
    
    Task<PreSignedUrlOutput> GetDownloadUrlAsync(string bucketName, string fileId, int expirationInMinutes = 5);
}