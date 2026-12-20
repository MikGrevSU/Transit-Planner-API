namespace TransitPlanner.API.DTOs.Journeys;

public record JourneyRequestDto(int FromStopId, int ToStopId, string? Time = null,
    bool AllowTransfers = true, int Limit = 5);

public record JourneyStopDto(int Id, string Name);

public record JourneyResponseDto(JourneyStopDto FromStop, JourneyStopDto ToStop,
    DateTimeOffset RequestedTime, IReadOnlyList<JourneyOptionDto> Journeys)
{
    /// <summary>Число вариантов после исключения повторов и применения limit.</summary>
    public int TotalResults => Journeys.Count;
}

public record JourneyOptionDto(IReadOnlyList<JourneySegmentDto> Segments)
{
    public bool IsRecommended { get; init; }
    public DateTimeOffset DepartureTime => Segments[0].DepartureTime;
    public DateTimeOffset ArrivalTime => Segments[^1].ArrivalTime;
    public int Transfers => Segments.Count - 1;
    public int TravelMinutes => Segments.Sum(s => s.DurationMinutes);
    public decimal WaitingMinutes => Segments.Sum(s => s.WaitingMinutes);
    public decimal TotalMinutes => TravelMinutes + WaitingMinutes;
}

public record JourneySegmentDto(int RouteId, string RouteNumber, string RouteName, string Direction,
    DateTimeOffset DepartureTime, DateTimeOffset ArrivalTime, decimal WaitingMinutes,
    IReadOnlyList<JourneyStopDto> Stops)
{
    public JourneyStopDto FromStop => Stops[0];
    public JourneyStopDto ToStop => Stops[^1];
    public int DurationMinutes => (int)(ArrivalTime - DepartureTime).TotalMinutes;
}

public record DepartureDto(int RouteId, string RouteNumber, string RouteName, string Direction,
    JourneyStopDto TerminalStop, DateTimeOffset DepartureTime, decimal WaitingMinutes);
