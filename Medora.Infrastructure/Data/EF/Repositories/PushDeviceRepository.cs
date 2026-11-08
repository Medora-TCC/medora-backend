using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class PushDeviceRepository(AppDbContext context) : IPushDeviceRepository
{
    public Task<PushDevice?> GetByToken(string token) =>
        context.PushDevices.FirstOrDefaultAsync(d => d.Token == token);

    public async Task Add(PushDevice device) =>
        await context.PushDevices.AddAsync(device);

    public Task RemoveToken(Guid userId, string token) =>
        context.PushDevices
            .Where(d => d.UserId == userId && d.Token == token)
            .ExecuteDeleteAsync();

    public Task RemoveTokens(IReadOnlyCollection<string> tokens) =>
        context.PushDevices
            .Where(d => tokens.Contains(d.Token))
            .ExecuteDeleteAsync();

    public Task<List<PushDevice>> ListByUsers(IReadOnlyCollection<Guid> userIds) =>
        context.PushDevices
            .AsNoTracking()
            .Where(d => userIds.Contains(d.UserId))
            .ToListAsync();
}
