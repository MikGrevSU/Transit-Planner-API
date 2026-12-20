using TransitPlanner.API.DTOs.RouteStops;
using TransitPlanner.API.Exceptions;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Interfaces.Services;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Services;

public class RouteStopService(IRouteStopRepository repository, IRouteRepository routes, IStopRepository stops) : IRouteStopService
{
    public async Task<List<RouteStopDto>> ListAsync(int routeId, CancellationToken ct)
    {
        await RequireRouteAsync(routeId, ct);
        var items = await repository.ListAsync(routeId, ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<RouteStopDto> GetAsync(int routeId, int id, CancellationToken ct)
    {
        return ToDto(await FindAsync(routeId, id, ct));
    }

    public async Task<RouteStopDto> CreateAsync(int routeId, CreateRouteStopDto input, CancellationToken ct)
    {
        await using var transaction = await repository.LockRouteAsync(routeId, ct);
        await RequireRouteAsync(routeId, ct);
        var entity = new RouteStop
        {
            RouteId = routeId,
            StopId = input.StopId,
            StopOrder = input.StopOrder,
            MinutesFromStart = input.MinutesFromStart
        };
        entity.Stop = await stops.FindAsync(input.StopId, ct)
            ?? throw ApiException.NotFound("Остановка не найдена.");
        await ValidateSequenceAsync(routeId, entity, ct);
        await repository.AddAsync(entity, ct);
        await transaction.CommitAsync(ct);
        return ToDto(entity);
    }

    public async Task<RouteStopDto> UpdateAsync(int routeId, int id, UpdateRouteStopDto input, CancellationToken ct)
    {
        await using var transaction = await repository.LockRouteAsync(routeId, ct);
        var entity = await FindAsync(routeId, id, ct);
        entity.StopId = input.StopId;
        entity.StopOrder = input.StopOrder;
        entity.MinutesFromStart = input.MinutesFromStart;
        entity.Stop = await stops.FindAsync(input.StopId, ct)
            ?? throw ApiException.NotFound("Остановка не найдена.");
        await ValidateSequenceAsync(routeId, entity, ct);
        await repository.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return ToDto(entity);
    }

    public async Task DeleteAsync(int routeId, int id, CancellationToken ct)
    {
        await using var transaction = await repository.LockRouteAsync(routeId, ct);
        var entity = await FindAsync(routeId, id, ct);
        if (entity.StopOrder == 1 && (await repository.ListAsync(routeId, ct)).Count > 1)
            throw ApiException.Conflict("Сначала удалите остальные позиции или замените первую остановку через PUT.");

        await repository.DeleteAsync(entity, ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<RouteStop> FindAsync(int routeId, int id, CancellationToken ct)
    {
        return await repository.FindAsync(routeId, id, ct)
            ?? throw ApiException.NotFound("Запись не найдена на указанном маршруте.");
    }

    private async Task RequireRouteAsync(int routeId, CancellationToken ct)
    {
        if (await routes.FindAsync(routeId, ct) is null)
            throw ApiException.NotFound("Маршрут не найден.");
    }

    private async Task ValidateSequenceAsync(int routeId, RouteStop candidate, CancellationToken ct)
    {
        var points = await repository.ListAsync(routeId, ct);
        points.RemoveAll(p => p.Id == candidate.Id);
        if (points.Any(p => p.StopOrder == candidate.StopOrder))
            throw ApiException.Conflict("Эта позиция на маршруте уже занята.");

        points.Add(candidate);
        points.Sort((a, b) => a.StopOrder.CompareTo(b.StopOrder));
        if (points[0].StopOrder != 1 || points[0].MinutesFromStart != 0)
            throw ApiException.Invalid("Первая остановка должна иметь позицию 1 и время 0 минут.");

        for (int i = 1; i < points.Count; i++)
        {
            if (points[i].MinutesFromStart <= points[i - 1].MinutesFromStart)
                throw ApiException.Invalid("Время от начала маршрута должно строго возрастать.");
        }
    }

    private static RouteStopDto ToDto(RouteStop x) =>
        new(x.Id, x.RouteId, x.StopId, x.Stop.Name, x.StopOrder, x.MinutesFromStart);
}
