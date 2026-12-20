using Microsoft.EntityFrameworkCore.Storage;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Interfaces.Repositories;

public interface IRouteStopRepository
{
    Task<List<RouteStop>> ListAsync(int routeId, CancellationToken ct);
    Task<RouteStop?> FindAsync(int routeId, int id, CancellationToken ct);
    Task AddAsync(RouteStop entity, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
    Task DeleteAsync(RouteStop entity, CancellationToken ct);
    Task<IDbContextTransaction> LockRouteAsync(int routeId, CancellationToken ct);
}
