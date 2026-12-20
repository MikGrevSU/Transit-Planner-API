using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransitPlanner.API.Data;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Repositories;

public class RouteStopRepository(AppDbContext db) : IRouteStopRepository
{
    public async Task<List<RouteStop>> ListAsync(int routeId, CancellationToken ct)
    {
        return await db.RouteStops.AsNoTracking().Include(p => p.Stop)
            .Where(p => p.RouteId == routeId).OrderBy(p => p.StopOrder).ToListAsync(ct);
    }

    public async Task<RouteStop?> FindAsync(int routeId, int id, CancellationToken ct)
    {
        return await db.RouteStops.Include(p => p.Stop)
            .SingleOrDefaultAsync(x => x.RouteId == routeId && x.Id == id, ct);
    }

    public async Task AddAsync(RouteStop entity, CancellationToken ct)
    {
        db.RouteStops.Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(RouteStop entity, CancellationToken ct)
    {
        db.RouteStops.Remove(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IDbContextTransaction> LockRouteAsync(int routeId, CancellationToken ct)
    {
        // Блокируем только изменяемый маршрут до завершения проверки и записи.
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM \"TransportRoutes\" WHERE \"Id\" = {routeId} FOR UPDATE", ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
