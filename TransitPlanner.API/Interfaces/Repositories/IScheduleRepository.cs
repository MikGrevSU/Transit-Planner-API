using TransitPlanner.API.Models;

namespace TransitPlanner.API.Interfaces.Repositories;

public interface IScheduleRepository
{
    Task<List<Schedule>> ListAsync(int? routeId, CancellationToken ct);
    Task<Schedule?> FindAsync(int id, CancellationToken ct);
    Task AddAsync(Schedule entity, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
    Task DeleteAsync(Schedule entity, CancellationToken ct);
}
