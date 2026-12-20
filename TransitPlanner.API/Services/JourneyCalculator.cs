using TransitPlanner.API.DTOs.Journeys;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Services;

internal static class JourneyCalculator
{
    private record Leg(TransportRoute Route, RouteStop From, RouteStop To);

    public static List<JourneyOptionDto> Find(List<TransportRoute> routes, JourneyRequestDto request,
        DateTimeOffset start, int transferMinutes, CancellationToken ct)
    {
        var active = routes.Where(r => r.IsActive && r.Schedules.Count > 0).ToList();
        var firstLegs = LegsFrom(active, request.FromStopId, request.ToStopId).ToList();
        var deadline = start.AddDays(1);
        var options = new List<JourneyOptionDto>();

        foreach (var leg in firstLegs.Where(l => l.To.StopId == request.ToStopId))
        {
            ct.ThrowIfCancellationRequested();
            var direct = NextSegment(leg, start, start);
            if (direct.ArrivalTime <= deadline)
                options.Add(new JourneyOptionDto([direct]));
        }

        if (request.AllowTransfers)
            options.AddRange(WithTransfer(firstLegs, active, request, start, transferMinutes, ct));

        var best = options.OrderBy(o => o.ArrivalTime)
            .ThenBy(o => o.Transfers)
            .ThenBy(o => o.WaitingMinutes)
            .ThenBy(o => o.Segments[0].RouteId)
            .ThenBy(o => o.Segments[^1].RouteId)
            .ThenBy(o => o.Segments[0].ToStop.Id)
            .DistinctBy(o => (o.Segments[0].RouteId, o.Segments[^1].RouteId, o.Segments[0].ToStop.Id))
            .Take(request.Limit).ToList();

        if (best.Count > 0)
            best[0] = best[0] with { IsRecommended = true };
        return best;
    }

    // Позиции упорядочены репозиторием. Разбираем каждое вхождение начальной остановки.
    private static IEnumerable<Leg> LegsFrom(List<TransportRoute> routes, int from, int to)
    {
        foreach (var route in routes)
        foreach (var origin in route.RouteStops.Where(p => p.StopId == from))
        {
            var visited = new HashSet<int> { from };
            foreach (var point in route.RouteStops.Where(p => p.StopOrder > origin.StopOrder))
            {
                if (!visited.Add(point.StopId))
                    break;

                yield return new Leg(route, origin, point);
                if (point.StopId == to)
                    break;
            }
        }
    }

    private static IEnumerable<Leg> LegsTo(List<TransportRoute> routes, int to)
    {
        foreach (var route in routes)
        foreach (var end in route.RouteStops.Where(p => p.StopId == to))
        {
            var visited = new HashSet<int> { to };
            foreach (var point in route.RouteStops.AsEnumerable().Reverse().Where(p => p.StopOrder < end.StopOrder))
            {
                if (!visited.Add(point.StopId))
                    break;

                yield return new Leg(route, point, end);
            }
        }
    }

    private static IEnumerable<JourneyOptionDto> WithTransfer(List<Leg> firstLegs, List<TransportRoute> routes,
        JourneyRequestDto request, DateTimeOffset start, int transferMinutes, CancellationToken ct)
    {
        var connections = LegsTo(routes, request.ToStopId).ToLookup(leg => leg.From.StopId);
        var deadline = start.AddDays(1);
        foreach (var leg in firstLegs)
        {
            ct.ThrowIfCancellationRequested();
            if (leg.To.StopId == request.ToStopId || !connections.Contains(leg.To.StopId))
                continue;

            var first = NextSegment(leg, start, start);
            var ready = first.ArrivalTime.AddMinutes(transferMinutes);
            if (ready >= deadline)
                continue;

            foreach (var next in connections[leg.To.StopId])
            {
                if (next.Route.Id == leg.Route.Id)
                    continue;

                var second = NextSegment(next, ready, first.ArrivalTime);
                if (second.ArrivalTime > deadline)
                    continue;

                // Совпасть может только остановка пересадки.
                if (first.Stops.Select(s => s.Id).Intersect(second.Stops.Skip(1).Select(s => s.Id)).Any())
                    continue;

                yield return new JourneyOptionDto([first, second]);
            }
        }
    }

    private static JourneySegmentDto NextSegment(Leg leg, DateTimeOffset ready, DateTimeOffset waitingSince)
    {
        var departure = NextVisits(leg.Route, leg.From, ready).Min();
        var arrival = departure.AddMinutes(leg.To.MinutesFromStart - leg.From.MinutesFromStart);
        var stops = leg.Route.RouteStops
            .Where(p => p.StopOrder >= leg.From.StopOrder && p.StopOrder <= leg.To.StopOrder)
            .Select(ToStop).ToList();
        return new JourneySegmentDto(leg.Route.Id, leg.Route.Number, leg.Route.Name, leg.Route.Direction,
            departure, arrival, Minutes(departure - waitingSince), stops);
    }

    private static IEnumerable<DateTimeOffset> NextVisits(TransportRoute route, RouteStop point, DateTimeOffset ready)
    {
        // Сдвигаем порог к первой остановке. Дата порога может оказаться вчерашней.
        var earliestStart = ready.AddMinutes(-point.MinutesFromStart);
        foreach (var schedule in route.Schedules)
        {
            var run = new DateTimeOffset(earliestStart.Date + schedule.DepartureTime.ToTimeSpan(), ready.Offset);
            if (run < earliestStart)
                run = run.AddDays(1);
            yield return run.AddMinutes(point.MinutesFromStart);
        }
    }

    public static List<DepartureDto> Departures(List<TransportRoute> routes, int id, DateTimeOffset start, int limit)
    {
        var departures = new List<DepartureDto>();
        foreach (var route in routes.Where(r => r.IsActive && r.RouteStops.Count > 1))
        {
            var terminal = route.RouteStops[^1];
            foreach (var point in route.RouteStops.Where(p => p.StopId == id && p.StopOrder < terminal.StopOrder))
            foreach (var time in NextVisits(route, point, start))
                departures.Add(new DepartureDto(route.Id, route.Number, route.Name, route.Direction,
                    ToStop(terminal), time, Minutes(time - start)));
        }

        return departures.OrderBy(d => d.DepartureTime).ThenBy(d => d.RouteId)
            .DistinctBy(d => (d.RouteId, d.DepartureTime)).Take(limit).ToList();
    }

    private static decimal Minutes(TimeSpan interval) => interval.Ticks / (decimal)TimeSpan.TicksPerMinute;

    private static JourneyStopDto ToStop(RouteStop point) => new(point.StopId, point.Stop.Name);
}
