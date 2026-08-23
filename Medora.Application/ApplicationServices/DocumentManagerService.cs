using Medora.Application.Dtos.Storage;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Domain.Models;

namespace Medora.Application.ApplicationServices;

public class DocumentManagerService(IUnitOfWork unitOfWork, IFileStorageService s3Service, IDocumentMetadataRepository documentMetadataRepository): IDocumentManagerService
{
    public async Task<string> UploadAndSaveMetadataAsync(UploadFileInput input, DocumentMetadata metadata)
    {
        await unitOfWork.BeginTransactionAsync();
        
        throw new NotImplementedException();
    }
}