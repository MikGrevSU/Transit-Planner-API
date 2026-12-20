using TransitPlanner.API.DTOs.Stops;
using TransitPlanner.API.Exceptions;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Models;
using TransitPlanner.API.Services;
using Xunit;

namespace TransitPlanner.Tests;

public class StopServiceTests
{
    private sealed class StopStore : IStopRepository
    {
        private readonly List<Stop> items = [];
        private int nextId = 1;
        public int Updates { get; private set; }

        public Task<List<Stop>> ListAsync(string? search, CancellationToken ct) =>
            Task.FromResult(items.Where(s => s.Name.Contains(search ?? "", StringComparison.OrdinalIgnoreCase)).ToList());

        public Task<Stop?> FindAsync(int id, CancellationToken ct) =>
            Task.FromResult(items.Find(s => s.Id == id));

        public Task AddAsync(Stop entity, CancellationToken ct)
        {
            entity.Id = nextId++;
            items.Add(entity);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct)
        {
            Updates++;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Stop entity, CancellationToken ct)
        {
            items.Remove(entity);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CreateTrimsNameAndReturnsPersistedId()
    {
        var service = new StopService(new StopStore());
        var input = new CreateStopDto { Name = "  Абая  ", Latitude = 43.2m };

        var result = await service.CreateAsync(input, default);

        Assert.Equal(new StopDto(1, "Абая", 43.2m, null), result);
        Assert.Equal(result, await service.GetAsync(result.Id, default));
    }

    [Fact]
    public async Task UpdateReplacesCoordinatesAndKeepsIdentifier()
    {
        var store = new StopStore();
        var service = new StopService(store);
        var stop = await service.CreateAsync(new CreateStopDto { Name = "Абая", Latitude = 43m }, default);

        var updated = await service.UpdateAsync(stop.Id, new UpdateStopDto { Name = "  ЦУМ ", Longitude = 76m }, default);

        Assert.Equal(new StopDto(stop.Id, "ЦУМ", null, 76m), updated);
        Assert.Equal(1, store.Updates);
        Assert.Equal(updated, await service.GetAsync(stop.Id, default));
    }

    [Fact]
    public async Task DeleteMakesStopUnavailableButKeepsOtherStops()
    {
        var service = new StopService(new StopStore());
        var first = await service.CreateAsync(new CreateStopDto { Name = "Абая" }, default);
        var second = await service.CreateAsync(new CreateStopDto { Name = "ЦУМ" }, default);

        await service.DeleteAsync(first.Id, default);

        var error = await Assert.ThrowsAsync<ApiException>(() => service.GetAsync(first.Id, default));
        Assert.Equal(404, error.Status);
        Assert.Equal(second, Assert.Single(await service.ListAsync(null, default)));
    }

    [Fact]
    public async Task MissingStopCannotBeUpdated()
    {
        var store = new StopStore();
        var service = new StopService(store);

        var error = await Assert.ThrowsAsync<ApiException>(() =>
            service.UpdateAsync(55, new UpdateStopDto { Name = "ЦУМ" }, default));

        Assert.Equal(404, error.Status);
        Assert.Equal(0, store.Updates);
    }
}
