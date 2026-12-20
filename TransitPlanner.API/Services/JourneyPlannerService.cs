using System.Globalization;
using Microsoft.Extensions.Options;
using TransitPlanner.API.DTOs.Journeys;
using TransitPlanner.API.Exceptions;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Interfaces.Services;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Services;

public class JourneyOptions
{
    public int MinimumTransferMinutes { get; set; } = 3;
    public TimeSpan AlmatyUtcOffset { get; set; } = TimeSpan.FromHours(5);
}

public class JourneyPlannerService(IJourneyRepository repository, TimeProvider clock,
    IOptions<JourneyOptions> options) : IJourneyPlannerService
{
    public async Task<JourneyResponseDto> PlanAsync(JourneyRequestDto request, CancellationToken ct)
    {
        int from = request.FromStopId, to = request.ToStopId;
        if (from <= 0 || to <= 0)
            throw ApiException.Invalid("Укажите положительные fromStopId и toStopId.");
        if (from == to)
            throw ApiException.Invalid("Выберите разные остановки отправления и прибытия.");

        var start = GetStart(request.Time, request.Limit);
        var stops = await repository.GetStopsAsync([from, to], ct);
        var origin = RequireStop(stops, from);
        var destination = RequireStop(stops, to);
        var routes = await repository.GetRoutesAsync(from, to, request.AllowTransfers, ct);
        var journeys = JourneyCalculator.Find(routes, request, start, options.Value.MinimumTransferMinutes, ct);
        return new JourneyResponseDto(origin, destination, start, journeys);
    }

    public async Task<List<DepartureDto>> DeparturesAsync(int id, string? time, int limit, CancellationToken ct)
    {
        if (id <= 0)
            throw ApiException.Invalid("Идентификатор остановки должен быть положительным.");

        var start = GetStart(time, limit);
        RequireStop(await repository.GetStopsAsync([id], ct), id);
        var routes = await repository.GetRoutesAsync(id, null, false, ct);
        return JourneyCalculator.Departures(routes, id, start, limit);
    }

    private static JourneyStopDto RequireStop(List<Stop> stops, int id)
    {
        var stop = stops.Find(s => s.Id == id)
            ?? throw ApiException.NotFound($"Остановка с идентификатором {id} не найдена.");
        return new JourneyStopDto(stop.Id, stop.Name);
    }

    private DateTimeOffset GetStart(string? time, int limit)
    {
        if (limit is < 1 or > 20)
            throw ApiException.Invalid("Параметр limit должен быть от 1 до 20.");

        // Одно местное расписание. Смещение не зависит от таблицы часовых поясов Windows.
        var now = clock.GetUtcNow().ToOffset(options.Value.AlmatyUtcOffset);
        if (time == null)
            return now;

        if (!TimeOnly.TryParseExact(time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
            throw ApiException.Invalid("Укажите время в формате HH:mm от 00:00 до 23:59.");

        var dateTime = now.Date + local.ToTimeSpan();
        return new DateTimeOffset(dateTime, now.Offset);
    }
}
