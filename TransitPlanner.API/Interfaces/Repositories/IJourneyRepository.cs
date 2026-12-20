using TransitPlanner.API.Models;

namespace TransitPlanner.API.Interfaces.Repositories;

public interface IJourneyRepository
{
    Task<List<Stop>> GetStopsAsync(int[] ids, CancellationToken ct);
    Task<List<TransportRoute>> GetRoutesAsync(int fromId, int? toId, bool allowTransfers, CancellationToken ct);
}
