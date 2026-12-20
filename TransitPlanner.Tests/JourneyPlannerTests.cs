using System.Globalization;
using Microsoft.Extensions.Options;
using TransitPlanner.API.DTOs.Journeys;
using TransitPlanner.API.Exceptions;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Models;
using TransitPlanner.API.Services;
using Xunit;

namespace TransitPlanner.Tests;

public class JourneyPlannerTests
{
    private static readonly DateTimeOffset Nine = new(2026, 12, 18, 9, 0, 0, TimeSpan.FromHours(5));
    private static readonly JourneyRequestDto Request = new(1, 3, "09:00");

    // В UTC ещё 17 декабря. Дата запроса должна определяться по Алматы.
    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 17, 20, 30, 0, TimeSpan.Zero);
    }

    private sealed class Network(List<TransportRoute> routes) : IJourneyRepository
    {
        public Task<List<Stop>> GetStopsAsync(int[] ids, CancellationToken ct) =>
            Task.FromResult(ids.Where(id => id <= 5).Select(Place).ToList());

        public Task<List<TransportRoute>> GetRoutesAsync(int fromId, int? toId, bool allowTransfers, CancellationToken ct) =>
            Task.FromResult(routes);
    }

    private static Stop Place(int id) => new() { Id = id, Name = $"Остановка {id}" };

    private static TransportRoute Route(int id, string schedule, params (int Id, int Minutes)[] path)
    {
        var route = new TransportRoute { Id = id, Name = $"Линия {id}", Number = id.ToString(), Direction = "Прямое" };
        foreach (var point in path)
        {
            route.RouteStops.Add(new RouteStop
            {
                Stop = Place(point.Id), StopId = point.Id, RouteId = id,
                StopOrder = route.RouteStops.Count + 1, MinutesFromStart = point.Minutes
            });
        }
        foreach (var time in schedule.Split(',', StringSplitOptions.RemoveEmptyEntries))
            route.Schedules.Add(new Schedule { RouteId = id, DepartureTime = TimeOnly.Parse(time, CultureInfo.InvariantCulture) });
        return route;
    }

    private static JourneyPlannerService Planner(params TransportRoute[] routes) =>
        new(new Network(routes.ToList()), new Clock(), Options.Create(new JourneyOptions()));

    private static Task<JourneyResponseDto> Plan(params TransportRoute[] routes) =>
        Planner(routes).PlanAsync(Request, default);

    private static TransportRoute First() => Route(12, "09:05", (1, 0), (2, 15));
    private static TransportRoute Second(string times = "09:25") => Route(45, times, (2, 0), (3, 15));

    [Fact]
    public async Task DirectTripIncludesIntermediateStopsInOrder()
    {
        var bus = Route(32, "09:05", (1, 0), (2, 10), (3, 25), (4, 30));

        var response = await Plan(bus);

        var trip = Assert.Single(response.Journeys);
        Assert.Equal(0, trip.Transfers);
        var segment = Assert.Single(trip.Segments);
        Assert.Equal(new[] { 1, 2, 3 }, segment.Stops.Select(s => s.Id));
        Assert.Equal("Остановка 2", segment.Stops[1].Name);
    }

    [Fact]
    public async Task AlreadyRunningBusCanReachBoardingStopAfterRequest()
    {
        var planner = Planner(Route(32, "09:00,09:30", (4, 0), (1, 10), (3, 35)));

        var response = await planner.PlanAsync(Request with { Time = "09:05" }, default);

        var trip = Assert.Single(response.Journeys);
        Assert.Equal(Nine.AddMinutes(10), trip.DepartureTime);
        Assert.Equal(Nine.AddMinutes(35), trip.ArrivalTime);
        Assert.Equal(5, trip.WaitingMinutes);
        Assert.Equal(25, trip.TravelMinutes);
        Assert.Equal(30, trip.TotalMinutes);
    }

    [Fact]
    public async Task TransferWaitIncludesMinimumExactlyOnce()
    {
        var response = await Plan(First(), Second());

        var trip = Assert.Single(response.Journeys);
        Assert.Equal(1, trip.Transfers);
        Assert.Equal(2, trip.Segments[0].ToStop.Id);
        Assert.Equal(trip.Segments[0].ToStop, trip.Segments[1].FromStop);
        Assert.Equal(5, trip.Segments[0].WaitingMinutes);
        Assert.Equal(5, trip.Segments[1].WaitingMinutes);
        Assert.Equal(10, trip.WaitingMinutes);
        Assert.Equal(30, trip.TravelMinutes);
        Assert.Equal(40, trip.TotalMinutes);
        Assert.Equal(Nine.AddMinutes(40), trip.ArrivalTime);
    }

    [Fact]
    public async Task DisconnectedStopsReturnEmptyListAndRequestDetails()
    {
        var response = await Plan(First(), Route(2, "09:25", (4, 0), (3, 4)));

        Assert.Equal(0, response.TotalResults);
        Assert.Empty(response.Journeys);
        Assert.Equal(1, response.FromStop.Id);
        Assert.Equal(3, response.ToStop.Id);
        Assert.Equal(Nine, response.RequestedTime);
        Assert.Equal(TimeSpan.FromHours(5), response.RequestedTime.Offset);
    }

    [Theory]
    [InlineData(1, 1, 400)]
    [InlineData(-1, 3, 400)]
    [InlineData(1, 0, 400)]
    [InlineData(99, 3, 404)]
    [InlineData(1, 99, 404)]
    public async Task InvalidEndpointsReturnExpectedStatus(int from, int to, int expected)
    {
        var request = new JourneyRequestDto(from, to, "09:00");

        var error = await Assert.ThrowsAsync<ApiException>(() => Planner().PlanAsync(request, default));

        Assert.Equal(expected, error.Status);
    }

    [Theory]
    [InlineData("9:00", 5)]
    [InlineData("24:00", 5)]
    [InlineData("09:60", 5)]
    [InlineData("09:00:00", 5)]
    [InlineData("09:00", 0)]
    [InlineData("09:00", 21)]
    public async Task RejectsInvalidTimeOrLimit(string time, int limit)
    {
        var request = Request with { Time = time, Limit = limit };

        var error = await Assert.ThrowsAsync<ApiException>(() => Planner().PlanAsync(request, default));

        Assert.Equal(400, error.Status);
    }

    [Fact]
    public async Task WrongDirectionIsNotUsable()
    {
        var response = await Plan(Route(1, "09:00", (3, 0), (1, 5)));

        Assert.Empty(response.Journeys);
    }

    [Fact]
    public async Task SecondBusMustReachDestinationAfterTransfer()
    {
        var response = await Plan(First(), Route(2, "09:25", (3, 0), (2, 5)));

        Assert.Empty(response.Journeys);
    }

    [Fact]
    public async Task NearestFutureBusWinsOverDepartedAndLaterBuses()
    {
        var response = await Plan(Route(1, "09:30,08:59,09:06", (1, 0), (3, 7)));

        var trip = Assert.Single(response.Journeys);
        Assert.Equal(Nine.AddMinutes(6), trip.DepartureTime);
        Assert.Equal(13, trip.TotalMinutes);
    }

    [Fact]
    public async Task BoardingExactlyAtRequestTimeNeedsNoWait()
    {
        var response = await Plan(Route(1, "09:00", (1, 0), (3, 7)));

        Assert.Equal(0, Assert.Single(response.Journeys).WaitingMinutes);
    }

    [Fact]
    public async Task InactiveRouteIsExcluded()
    {
        var route = Route(1, "09:00", (1, 0), (3, 7));
        route.IsActive = false;

        var response = await Plan(route);

        Assert.Empty(response.Journeys);
    }

    [Fact]
    public async Task RouteWithoutScheduleIsExcluded()
    {
        var response = await Plan(Route(1, "", (1, 0), (3, 7)));

        Assert.Empty(response.Journeys);
    }

    [Theory]
    [InlineData("09:22,09:30", 30)]
    [InlineData("09:23,09:30", 23)]
    public async Task TransferRequiresAtLeastThreeMinutes(string times, int expected)
    {
        var response = await Plan(First(), Second(times));

        var trip = Assert.Single(response.Journeys);
        Assert.Equal(Nine.AddMinutes(expected), trip.Segments[1].DepartureTime);
        Assert.Equal(expected - 20, trip.Segments[1].WaitingMinutes);
    }

    [Fact]
    public async Task LongerConfiguredMinimumCanRuleOutConnection()
    {
        var planner = new JourneyPlannerService(new Network([First(), Second()]), new Clock(),
            Options.Create(new JourneyOptions { MinimumTransferMinutes = 6 }));

        var response = await planner.PlanAsync(Request, default);

        Assert.Empty(response.Journeys);
    }

    [Fact]
    public async Task EarlierArrivalWithTransferIsRecommendedOverDirectBus()
    {
        var slow = Route(3, "09:00", (1, 0), (3, 50));

        var result = await Plan(slow, First(), Second());

        Assert.Equal(2, result.TotalResults);
        Assert.True(result.Journeys[0].IsRecommended);
        Assert.Equal(1, result.Journeys[0].Transfers);
        Assert.Equal(40, result.Journeys[0].TotalMinutes);
        Assert.False(result.Journeys[1].IsRecommended);
        Assert.Equal(50, result.Journeys[1].TotalMinutes);
    }

    [Fact]
    public async Task EqualArrivalsPreferFewerTransfersThenLessWaiting()
    {
        var a = Route(1, "09:20", (1, 0), (3, 20));
        var b = Route(2, "09:15", (1, 0), (3, 25));

        var result = await Plan(First(), Second(), a, b);

        Assert.Equal(new[] { 2, 1, 12 }, result.Journeys.Select(j => j.Segments[0].RouteId));
        Assert.Single(result.Journeys, j => j.IsRecommended);
    }

    [Fact]
    public async Task AllowTransfersFalseKeepsOnlyDirectTrips()
    {
        var planner = Planner(First(), Second(), Route(3, "09:00", (1, 0), (3, 50)));

        var result = await planner.PlanAsync(Request with { AllowTransfers = false }, default);

        Assert.Equal(0, Assert.Single(result.Journeys).Transfers);
    }

    [Fact]
    public async Task LimitAppliesAfterSorting()
    {
        var planner = Planner(Route(1, "09:00", (1, 0), (3, 50)), Route(2, "09:05", (1, 0), (3, 10)));

        var result = await planner.PlanAsync(Request with { Limit = 1 }, default);

        Assert.Equal(1, result.TotalResults);
        Assert.Equal(15, Assert.Single(result.Journeys).TotalMinutes);
    }

    [Fact]
    public async Task MidnightTransferUsesNextCalendarDate()
    {
        var planner = Planner(Route(1, "23:45", (1, 0), (2, 14)), Route(2, "00:02", (2, 0), (3, 10)));

        var result = await planner.PlanAsync(Request with { Time = "23:40" }, default);

        var trip = Assert.Single(result.Journeys);
        Assert.Equal(Nine.AddHours(15).AddMinutes(12), trip.ArrivalTime);
        Assert.Equal(32, trip.TotalMinutes);
        Assert.Equal(3, trip.Segments[1].WaitingMinutes);
    }

    [Fact]
    public async Task YesterdayRunIsStillAvailableAfterMidnight()
    {
        var planner = Planner(Route(1, "23:55", (4, 0), (1, 10), (3, 18)));

        var result = await planner.PlanAsync(Request with { Time = "00:01" }, default);

        var trip = Assert.Single(result.Journeys);
        Assert.Equal(Nine.AddHours(-9).AddMinutes(5), trip.DepartureTime);
        Assert.Equal(12, trip.TotalMinutes);
    }

    [Theory]
    [InlineData(10, 1)]
    [InlineData(11, 0)]
    public async Task ArrivalDeadlineIsInclusive(int minutes, int count)
    {
        var response = await Plan(Route(1, "08:50", (1, 0), (3, minutes)));

        Assert.Equal(count, response.TotalResults);
    }

    [Fact]
    public async Task RepeatedBoardingStopKeepsBestOccurrenceOnly()
    {
        var response = await Plan(Route(1, "08:55,09:10", (1, 0), (2, 5), (1, 10), (3, 20)));

        var trip = Assert.Single(response.Journeys);
        Assert.Equal(15, trip.TotalMinutes);
        Assert.Equal(10, trip.TravelMinutes);
    }

    [Fact]
    public async Task TransferCannotRevisitAnEarlierStop()
    {
        var first = Route(1, "09:00", (1, 0), (4, 5), (2, 10));
        var second = Route(2, "09:15", (2, 0), (4, 5), (3, 10));

        var response = await Plan(first, second);

        Assert.DoesNotContain(response.Journeys, j => j.Segments[0].ToStop.Id == 2);
        Assert.Equal(4, Assert.Single(response.Journeys).Segments[0].ToStop.Id);
    }

    [Fact]
    public async Task DeparturesUseCurrentAlmatyTimeAndSkipTerminals()
    {
        var planner = Planner(Route(1, "01:00,01:27,01:32", (2, 0), (1, 5), (3, 8)),
            Route(2, "01:31", (3, 0), (1, 1)));

        var departures = await planner.DeparturesAsync(1, null, 2, default);

        Assert.Equal(new decimal[] { 2, 7 }, departures.Select(d => d.WaitingMinutes));
        Assert.All(departures, d => Assert.Equal(3, d.TerminalStop.Id));
    }
}
