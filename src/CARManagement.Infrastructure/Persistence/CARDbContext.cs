using CARManagement.Domain.Modules.CARs;
using Microsoft.EntityFrameworkCore;

namespace CARManagement.Infrastructure.Persistence;

public sealed class CARDbContext : DbContext
{
    public CARDbContext(DbContextOptions<CARDbContext> options) : base(options) { }
    public DbSet<CARRequest> CARRequests => Set<CARRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CARDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
