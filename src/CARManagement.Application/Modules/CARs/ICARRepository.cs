namespace CARManagement.Application.Modules.CARs;

public interface ICARRepository
{
    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
