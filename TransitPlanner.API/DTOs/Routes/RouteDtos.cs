using System.ComponentModel.DataAnnotations;

namespace TransitPlanner.API.DTOs.Routes;

public abstract class RouteInput
{
    [Required(ErrorMessage = "Укажите номер маршрута.")]
    [MaxLength(20, ErrorMessage = "Номер не должен превышать 20 символов.")]
    public string Number { get; init; } = "";

    [Required(ErrorMessage = "Укажите название маршрута.")]
    [MaxLength(150, ErrorMessage = "Название не должно превышать 150 символов.")]
    public string Name { get; init; } = "";

    [Required(ErrorMessage = "Укажите направление.")]
    [MaxLength(150, ErrorMessage = "Направление не должно превышать 150 символов.")]
    public string Direction { get; init; } = "";

    public bool IsActive { get; init; } = true;
}

public sealed class CreateRouteDto : RouteInput;
public sealed class UpdateRouteDto : RouteInput;

public record RouteDto(int Id, string Number, string Name, string Direction, bool IsActive);
