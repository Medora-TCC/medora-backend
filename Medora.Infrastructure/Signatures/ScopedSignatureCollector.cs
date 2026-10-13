using Medora.Application.Interfaces.Services.Signatures;
using Medora.Application.UseCases.Signatures.CollectSignature;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Infrastructure.Signatures;

/// <summary>
/// Dá a cada documento assinado o seu próprio <c>AppDbContext</c>, em vez de um
/// compartilhado por toda a rodada do worker.
/// </summary>
public sealed class ScopedSignatureCollector(IServiceScopeFactory scopeFactory)
    : IScopedSignatureCollector
{
    public async Task<bool> CollectAsync(long documentSignatureId, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        var collect = scope.ServiceProvider.GetRequiredService<CollectSignatureUseCase>();

        return await collect.Execute(documentSignatureId, cancellationToken);
    }
}
