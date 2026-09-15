using Medora.Application.Dtos.Storage;

namespace Medora.Application.Interfaces.Services.Storage;

public interface IFileStorageService
{
    Task<string> UploadFileAsync(UploadFileInput input);
    Task DeleteFileAsync(string bucketName, string fileId);
    
    Task<byte[]> DownloadFileAsync(string bucketName, string fileId);
    
    Task<PreSignedUrlOutput> GetDownloadUrlAsync(string bucketName, string fileId, int expirationInMinutes = 5);
}