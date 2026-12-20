using TransitPlanner.API.DTOs.RouteStops;

namespace TransitPlanner.API.Interfaces.Services;

public interface IRouteStopService
{
    Task<List<RouteStopDto>> ListAsync(int routeId, CancellationToken ct);
    Task<RouteStopDto> GetAsync(int routeId, int id, CancellationToken ct);
    Task<RouteStopDto> CreateAsync(int routeId, CreateRouteStopDto input, CancellationToken ct);
    Task<RouteStopDto> UpdateAsync(int routeId, int id, UpdateRouteStopDto input, CancellationToken ct);
    Task DeleteAsync(int routeId, int id, CancellationToken ct);
}
