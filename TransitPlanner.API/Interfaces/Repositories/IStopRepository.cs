using TransitPlanner.API.Models;

namespace TransitPlanner.API.Interfaces.Repositories;

public interface IStopRepository
{
    Task<List<Stop>> ListAsync(string? search, CancellationToken ct);
    Task<Stop?> FindAsync(int id, CancellationToken ct);
    Task AddAsync(Stop entity, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
    Task DeleteAsync(Stop entity, CancellationToken ct);
}
