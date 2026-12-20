using TransitPlanner.API.DTOs.Journeys;

namespace TransitPlanner.API.Interfaces.Services;

public interface IJourneyPlannerService
{
    Task<JourneyResponseDto> PlanAsync(JourneyRequestDto request, CancellationToken ct);
    Task<List<DepartureDto>> DeparturesAsync(int id, string? time, int limit, CancellationToken ct);
}
