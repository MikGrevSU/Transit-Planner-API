using System.ComponentModel.DataAnnotations;

namespace TransitPlanner.API.DTOs.Stops;

public abstract class StopInput
{
    [Required(ErrorMessage = "Укажите название остановки.")]
    [MaxLength(150, ErrorMessage = "Название не должно превышать 150 символов.")]
    public string Name { get; init; } = "";

    [Range(typeof(decimal), "-90", "90", ErrorMessage = "Широта должна быть от −90 до 90.")]
    public decimal? Latitude { get; init; }

    [Range(typeof(decimal), "-180", "180", ErrorMessage = "Долгота должна быть от −180 до 180.")]
    public decimal? Longitude { get; init; }
}

public sealed class CreateStopDto : StopInput;
public sealed class UpdateStopDto : StopInput;

public record StopDto(int Id, string Name, decimal? Latitude, decimal? Longitude);
