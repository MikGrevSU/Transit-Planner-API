namespace TransitPlanner.API.Models;

public class TransportRoute
{
    public int Id { get; set; }
    public required string Number { get; set; }
    public required string Name { get; set; }
    public required string Direction { get; set; }
    public bool IsActive { get; set; } = true;

    public List<RouteStop> RouteStops { get; } = [];
    public List<Schedule> Schedules { get; } = [];
}
