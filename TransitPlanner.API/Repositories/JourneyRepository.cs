using Microsoft.EntityFrameworkCore;
using TransitPlanner.API.Data;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Repositories;

public class JourneyRepository(AppDbContext db) : IJourneyRepository
{
    public Task<List<Stop>> GetStopsAsync(int[] ids, CancellationToken ct) =>
        db.Stops.AsNoTracking().Where(s => ids.Contains(s.Id)).ToListAsync(ct);

    public Task<List<TransportRoute>> GetRoutesAsync(int fromId, int? toId, bool allowTransfers, CancellationToken ct)
    {
        var routes = db.TransportRoutes.AsNoTracking().Where(r => r.IsActive && r.Schedules.Any());
        if (toId == null)
            routes = routes.Where(r => r.RouteStops.Any(p => p.StopId == fromId));
        else if (allowTransfers)
            routes = routes.Where(r => r.RouteStops.Any(p => p.StopId == fromId || p.StopId == toId));
        else
            routes = routes.Where(r => r.RouteStops.Any(p => p.StopId == fromId)
                && r.RouteStops.Any(p => p.StopId == toId));

        // Раздельная загрузка коллекций не перемножает позиции на число рейсов.
        return routes.AsSplitQuery()
            .Include(r => r.RouteStops.OrderBy(p => p.StopOrder)).ThenInclude(p => p.Stop)
            .Include(r => r.Schedules)
            .ToListAsync(ct);
    }
}
