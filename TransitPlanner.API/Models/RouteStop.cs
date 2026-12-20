namespace TransitPlanner.API.Models;

public class RouteStop
{
    public int Id { get; set; }
    public int RouteId { get; set; }
    public int StopId { get; set; }
    public int StopOrder { get; set; }
    public int MinutesFromStart { get; set; }

    public TransportRoute Route { get; set; } = null!;
    public Stop Stop { get; set; } = null!;
}
