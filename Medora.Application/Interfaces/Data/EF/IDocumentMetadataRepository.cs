using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IDocumentMetadataRepository
{
    Task AddAsync(DocumentMetadata metadata);
    
    Task UpdateAsync(DocumentMetadata metadata);
}