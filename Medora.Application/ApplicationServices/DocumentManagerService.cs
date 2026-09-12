using Medora.Application.Dtos.Storage;
using Medora.Application.Interfaces.ApplicationServices.Storage;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Domain.Models;

namespace Medora.Application.ApplicationServices;

public class DocumentManagerService(
    IUnitOfWork unitOfWork,
    IFileStorageService fileStorageService,
    IDocumentMetadataRepository documentMetadataRepository) : IDocumentManagerService
{
    public async Task<string> UploadAndSaveMetadataAsync(UploadFileInput input, DocumentMetadata metadata)
    {
        await unitOfWork.BeginTransactionAsync();
        var generatedFileId = string.Empty;

        try
        {
            await documentMetadataRepository.AddAsync(metadata);

            generatedFileId = await fileStorageService.UploadFileAsync(input);

            metadata.Key = generatedFileId;
            await documentMetadataRepository.UpdateAsync(metadata);

            await unitOfWork.CommitAsync();

            return generatedFileId;
        }
        catch (Exception)
        {
            await unitOfWork.RollbackAsync();

            if (!string.IsNullOrEmpty(generatedFileId))
                await fileStorageService.DeleteFileAsync(input.BucketName, generatedFileId);
            throw;
        }
    }
}