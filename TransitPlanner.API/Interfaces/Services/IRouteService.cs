using TransitPlanner.API.DTOs.Routes;

namespace TransitPlanner.API.Interfaces.Services;

public interface IRouteService
{
    Task<List<RouteDto>> ListAsync(CancellationToken ct);
    Task<List<RouteDto>> ListByStopAsync(int stopId, CancellationToken ct);
    Task<RouteDto> GetAsync(int id, CancellationToken ct);
    Task<RouteDto> CreateAsync(CreateRouteDto input, CancellationToken ct);
    Task<RouteDto> UpdateAsync(int id, UpdateRouteDto input, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}
