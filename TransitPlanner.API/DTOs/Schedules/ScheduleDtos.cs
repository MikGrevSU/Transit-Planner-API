using System.ComponentModel.DataAnnotations;

namespace TransitPlanner.API.DTOs.Schedules;

public abstract class ScheduleInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Укажите положительный идентификатор маршрута.")]
    public required int RouteId { get; init; }

    /// <summary>Местное время отправления с первой остановки в формате ЧЧ:ММ:СС.</summary>
    public required TimeOnly DepartureTime { get; init; }
}

public sealed class CreateScheduleDto : ScheduleInput;
public sealed class UpdateScheduleDto : ScheduleInput;

public record ScheduleDto(int Id, int RouteId, string RouteNumber, string RouteName, string Direction, TimeOnly DepartureTime);
