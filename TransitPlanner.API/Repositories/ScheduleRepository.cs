using Microsoft.EntityFrameworkCore;
using TransitPlanner.API.Data;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Repositories;

public class ScheduleRepository(AppDbContext db) : IScheduleRepository
{
    public async Task<List<Schedule>> ListAsync(int? routeId, CancellationToken ct)
    {
        var query = db.Schedules.AsNoTracking().Include(s => s.Route).AsQueryable();
        if (routeId.HasValue)
            query = query.Where(s => s.RouteId == routeId.Value);

        return await query.OrderBy(s => s.DepartureTime).ThenBy(s => s.RouteId).ToListAsync(ct);
    }

    public async Task<Schedule?> FindAsync(int id, CancellationToken ct)
    {
        return await db.Schedules.Include(s => s.Route)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task AddAsync(Schedule entity, CancellationToken ct)
    {
        db.Schedules.Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Schedule entity, CancellationToken ct)
    {
        db.Schedules.Remove(entity);
        await db.SaveChangesAsync(ct);
    }
}
