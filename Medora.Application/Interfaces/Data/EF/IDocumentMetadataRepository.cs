using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IDocumentMetadataRepository
{
    Task SaveAsync(DocumentMetadata metadata);
}