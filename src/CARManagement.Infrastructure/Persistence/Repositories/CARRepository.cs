using CARManagement.Application.Modules.CARs;
using Microsoft.EntityFrameworkCore;

namespace CARManagement.Infrastructure.Persistence.Repositories;

public sealed class CARRepository : ICARRepository
{
    private readonly CARDbContext _dbContext;
    public CARRepository(CARDbContext dbContext) => _dbContext = dbContext;

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
        => _dbContext.CARRequests.CountAsync(cancellationToken);
}
