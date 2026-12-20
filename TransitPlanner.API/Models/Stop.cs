namespace TransitPlanner.API.Models;

public class Stop
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }

    public List<RouteStop> RouteStops { get; } = [];
}
