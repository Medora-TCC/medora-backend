using Amazon.S3;
using Amazon.S3.Model;
using Medora.Application.Dtos.Storage;
using Medora.Application.Interfaces.Services.Storage;

namespace Medora.Infrastructure.Storage;

public class MinioFileStorageService(IAmazonS3 s3Client) : IFileStorageService
{
    public async Task<string> UploadFileAsync(UploadFileInput input)
    {
        var fileExtension = Path.GetExtension(input.OriginalFileName);
        var fileId = $"{Guid.NewGuid()}{fileExtension}";

        var putRequest = new PutObjectRequest
        {
            BucketName = input.BucketName,
            Key = fileId,
            InputStream = input.FileStream,
            ContentType = input.ContentType,

            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
        };
        
        await s3Client.PutObjectAsync(putRequest);

        return fileId;
    }

    public async Task DeleteFileAsync(string bucketName, string fileId)
    {
        var deleteRequest = new DeleteObjectRequest
        {
            BucketName = bucketName,
            Key = fileId
        };

        await s3Client.DeleteObjectAsync(deleteRequest);
    }

    public async Task<PreSignedUrlOutput> GetDownloadUrlAsync(string bucketName, string fileId, int expirationInMinutes = 5)
    {
        var expirationDate = DateTime.UtcNow.AddMinutes(expirationInMinutes);

        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucketName,
            Key = fileId,
            Verb = HttpVerb.GET,
            Expires = expirationDate
        };
        
        var url = await s3Client.GetPreSignedURLAsync(request);

        var output = new PreSignedUrlOutput(fileId, url, expirationDate);

        return output;
    }
}