using Microsoft.EntityFrameworkCore;
using TransitPlanner.API.Data;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Repositories;

public class RouteRepository(AppDbContext db) : IRouteRepository
{
    public async Task<List<TransportRoute>> ListAsync(CancellationToken ct)
    {
        return await db.TransportRoutes.AsNoTracking()
            .OrderBy(r => r.Number).ThenBy(r => r.Direction).ToListAsync(ct);
    }

    public Task<List<TransportRoute>> ListByStopAsync(int stopId, CancellationToken ct) =>
        db.TransportRoutes.AsNoTracking().Where(r => r.RouteStops.Any(p => p.StopId == stopId))
            .OrderBy(r => r.Number).ThenBy(r => r.Direction).ToListAsync(ct);

    public async Task<TransportRoute?> FindAsync(int id, CancellationToken ct)
    {
        return await db.TransportRoutes
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task AddAsync(TransportRoute entity, CancellationToken ct)
    {
        db.TransportRoutes.Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(TransportRoute entity, CancellationToken ct)
    {
        db.TransportRoutes.Remove(entity);
        await db.SaveChangesAsync(ct);
    }
}
