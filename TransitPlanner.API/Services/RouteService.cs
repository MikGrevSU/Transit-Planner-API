using TransitPlanner.API.DTOs.Routes;
using TransitPlanner.API.Exceptions;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Interfaces.Services;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Services;

public class RouteService(IRouteRepository repository, IStopRepository stops) : IRouteService
{
    public async Task<List<RouteDto>> ListAsync(CancellationToken ct)
    {
        var items = await repository.ListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<List<RouteDto>> ListByStopAsync(int stopId, CancellationToken ct)
    {
        if (stopId <= 0)
            throw ApiException.Invalid("Идентификатор остановки должен быть положительным.");
        if (await stops.FindAsync(stopId, ct) == null)
            throw ApiException.NotFound("Остановка не найдена.");
        var items = await repository.ListByStopAsync(stopId, ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<RouteDto> GetAsync(int id, CancellationToken ct)
    {
        return ToDto(await FindAsync(id, ct));
    }

    public async Task<RouteDto> CreateAsync(CreateRouteDto input, CancellationToken ct)
    {
        var entity = new TransportRoute
        {
            Number = input.Number.Trim(),
            Name = input.Name.Trim(),
            Direction = input.Direction.Trim(),
            IsActive = input.IsActive
        };
        await repository.AddAsync(entity, ct);
        return ToDto(entity);
    }

    public async Task<RouteDto> UpdateAsync(int id, UpdateRouteDto input, CancellationToken ct)
    {
        var entity = await FindAsync(id, ct);
        entity.Number = input.Number.Trim();
        entity.Name = input.Name.Trim();
        entity.Direction = input.Direction.Trim();
        entity.IsActive = input.IsActive;
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await FindAsync(id, ct);
        await repository.DeleteAsync(entity, ct);
    }

    private async Task<TransportRoute> FindAsync(int id, CancellationToken ct)
    {
        return await repository.FindAsync(id, ct)
            ?? throw ApiException.NotFound("Маршрут не найден.");
    }

    private static RouteDto ToDto(TransportRoute x) =>
        new(x.Id, x.Number, x.Name, x.Direction, x.IsActive);
}
