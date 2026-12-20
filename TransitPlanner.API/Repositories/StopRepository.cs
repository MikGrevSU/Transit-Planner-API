using Microsoft.EntityFrameworkCore;
using TransitPlanner.API.Data;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Repositories;

public class StopRepository(AppDbContext db) : IStopRepository
{
    public async Task<List<Stop>> ListAsync(string? search, CancellationToken ct)
    {
        var query = db.Stops.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(s => s.Name.ToLower().Contains(term));
        }

        return await query.OrderBy(s => s.Name).ThenBy(s => s.Id).ToListAsync(ct);
    }

    public async Task<Stop?> FindAsync(int id, CancellationToken ct)
    {
        return await db.Stops
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task AddAsync(Stop entity, CancellationToken ct)
    {
        db.Stops.Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Stop entity, CancellationToken ct)
    {
        db.Stops.Remove(entity);
        await db.SaveChangesAsync(ct);
    }
}
