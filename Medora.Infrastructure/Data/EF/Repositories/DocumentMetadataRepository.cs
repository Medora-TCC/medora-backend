using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DocumentMetadataRepository(AppDbContext context) : IDocumentMetadataRepository
{
    public async Task AddAsync(DocumentMetadata metadata)
    {
        await context.AddAsync(metadata);
    }

    public Task UpdateAsync(DocumentMetadata metadata)
    {
        context.Update(metadata);
        
        return Task.CompletedTask;
    }
}