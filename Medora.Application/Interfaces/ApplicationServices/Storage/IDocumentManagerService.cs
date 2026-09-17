using Medora.Application.Dtos.Storage;
using Medora.Domain.Models;

namespace Medora.Application.Interfaces.ApplicationServices.Storage;

public interface IDocumentManagerService
{
    Task<string> UploadAndSaveMetadataAsync(UploadFileInput input, DocumentMetadata metadata);
}