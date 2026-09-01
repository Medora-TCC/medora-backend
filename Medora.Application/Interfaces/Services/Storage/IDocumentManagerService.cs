using Medora.Application.Dtos.Storage;
using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Services.Storage;

public interface IDocumentManagerService
{
    Task<string> UploadAndSaveMetadataAsync(UploadFileInput input, DocumentMetadata metadata);
}