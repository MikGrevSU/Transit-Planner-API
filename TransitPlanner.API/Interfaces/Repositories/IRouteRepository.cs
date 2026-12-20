using TransitPlanner.API.Models;

namespace TransitPlanner.API.Interfaces.Repositories;

public interface IRouteRepository
{
    Task<List<TransportRoute>> ListAsync(CancellationToken ct);
    Task<List<TransportRoute>> ListByStopAsync(int stopId, CancellationToken ct);
    Task<TransportRoute?> FindAsync(int id, CancellationToken ct);
    Task AddAsync(TransportRoute entity, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
    Task DeleteAsync(TransportRoute entity, CancellationToken ct);
}
