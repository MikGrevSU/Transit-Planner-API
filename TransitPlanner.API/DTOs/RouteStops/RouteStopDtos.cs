using System.ComponentModel.DataAnnotations;

namespace TransitPlanner.API.DTOs.RouteStops;

public abstract class RouteStopInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Укажите положительный идентификатор остановки.")]
    public required int StopId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "Позиция должна быть больше нуля.")]
    public required int StopOrder { get; init; }

    [Range(0, int.MaxValue, ErrorMessage = "Время не может быть отрицательным.")]
    public required int MinutesFromStart { get; init; }
}

public sealed class CreateRouteStopDto : RouteStopInput;
public sealed class UpdateRouteStopDto : RouteStopInput;

public record RouteStopDto(int Id, int RouteId, int StopId, string StopName, int StopOrder, int MinutesFromStart);
