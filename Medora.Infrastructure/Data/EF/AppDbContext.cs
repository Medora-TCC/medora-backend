using Medora.Application.Interfaces.Data;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    
    // public DbSet<>

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
    
    public async Task<bool> CommitAsync()
    {
        return await SaveChangesAsync() > 0;
    }
}