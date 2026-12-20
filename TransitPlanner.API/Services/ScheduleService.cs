using TransitPlanner.API.DTOs.Schedules;
using TransitPlanner.API.Exceptions;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Interfaces.Services;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Services;

public class ScheduleService(IScheduleRepository repository, IRouteRepository routes) : IScheduleService
{
    public async Task<List<ScheduleDto>> ListAsync(int? routeId, CancellationToken ct)
    {
        var items = await repository.ListAsync(routeId, ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<List<ScheduleDto>> ListByRouteAsync(int id, CancellationToken ct)
    {
        if (id <= 0)
            throw ApiException.Invalid("Идентификатор маршрута должен быть положительным.");
        if (await routes.FindAsync(id, ct) == null)
            throw ApiException.NotFound("Маршрут не найден.");
        return await ListAsync(id, ct);
    }

    public async Task<ScheduleDto> GetAsync(int id, CancellationToken ct)
    {
        return ToDto(await FindAsync(id, ct));
    }

    public async Task<ScheduleDto> CreateAsync(CreateScheduleDto input, CancellationToken ct)
    {
        var entity = new Schedule
        {
            RouteId = input.RouteId,
            DepartureTime = input.DepartureTime
        };
        entity.Route = await routes.FindAsync(input.RouteId, ct)
            ?? throw ApiException.NotFound("Маршрут не найден.");
        await repository.AddAsync(entity, ct);
        return ToDto(entity);
    }

    public async Task<ScheduleDto> UpdateAsync(int id, UpdateScheduleDto input, CancellationToken ct)
    {
        var entity = await FindAsync(id, ct);
        entity.RouteId = input.RouteId;
        entity.DepartureTime = input.DepartureTime;
        entity.Route = await routes.FindAsync(input.RouteId, ct)
            ?? throw ApiException.NotFound("Маршрут не найден.");
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await FindAsync(id, ct);
        await repository.DeleteAsync(entity, ct);
    }

    private async Task<Schedule> FindAsync(int id, CancellationToken ct)
    {
        return await repository.FindAsync(id, ct)
            ?? throw ApiException.NotFound("Отправление не найдено.");
    }

    private static ScheduleDto ToDto(Schedule x) =>
        new(x.Id, x.RouteId, x.Route.Number, x.Route.Name, x.Route.Direction, x.DepartureTime);
}
