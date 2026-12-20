using TransitPlanner.API.DTOs.Stops;
using TransitPlanner.API.Exceptions;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Interfaces.Services;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Services;

public class StopService(IStopRepository repository) : IStopService
{
    public async Task<List<StopDto>> ListAsync(string? search, CancellationToken ct)
    {
        var items = await repository.ListAsync(search, ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<StopDto> GetAsync(int id, CancellationToken ct)
    {
        return ToDto(await FindAsync(id, ct));
    }

    public async Task<StopDto> CreateAsync(CreateStopDto input, CancellationToken ct)
    {
        var entity = new Stop
        {
            Name = input.Name.Trim(),
            Latitude = input.Latitude,
            Longitude = input.Longitude
        };
        await repository.AddAsync(entity, ct);
        return ToDto(entity);
    }

    public async Task<StopDto> UpdateAsync(int id, UpdateStopDto input, CancellationToken ct)
    {
        var entity = await FindAsync(id, ct);
        entity.Name = input.Name.Trim();
        entity.Latitude = input.Latitude;
        entity.Longitude = input.Longitude;
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await FindAsync(id, ct);
        await repository.DeleteAsync(entity, ct);
    }

    private async Task<Stop> FindAsync(int id, CancellationToken ct)
    {
        return await repository.FindAsync(id, ct)
            ?? throw ApiException.NotFound("Остановка не найдена.");
    }

    private static StopDto ToDto(Stop x) =>
        new(x.Id, x.Name, x.Latitude, x.Longitude);
}
