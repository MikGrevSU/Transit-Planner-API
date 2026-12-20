namespace TransitPlanner.API.Models;

public class Schedule
{
    public int Id { get; set; }
    public int RouteId { get; set; }
    public TimeOnly DepartureTime { get; set; }

    public TransportRoute Route { get; set; } = null!;
}
