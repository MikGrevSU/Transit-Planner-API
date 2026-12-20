using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TransitPlanner.API.DTOs.Journeys;
using TransitPlanner.API.Interfaces.Services;

namespace TransitPlanner.API.Controllers;

[ApiController]
[Route("api/journeys")]
public class JourneysController(IJourneyPlannerService planner) : ControllerBase
{
    /// <summary>Подобрать поездки с прибытием в ближайшие 24 часа.</summary>
    /// <remarks>
    /// Пример GET /api/journeys/plan?fromStopId=8&amp;toStopId=7&amp;time=09:00
    /// Время в ответе соответствует ISO 8601 со смещением Алматы. Длительности в минутах.
    /// Первым возвращается рекомендованный вариант. При отсутствии пути список journeys пуст.
    /// </remarks>
    /// <param name="fromStopId">Начальная остановка, например 8.</param>
    /// <param name="toStopId">Конечная остановка, например 7.</param>
    /// <param name="ct">Отмена при отключении клиента.</param>
    /// <param name="time">Сегодня по Алматы, HH:mm, например 09:00. Без значения используется текущее время.</param>
    /// <param name="allowTransfers">Разрешить одну пересадку. По умолчанию да.</param>
    /// <param name="limit">Число лучших вариантов от 1 до 20, по умолчанию 5.</param>
    /// <response code="200">Остановки, время запроса и варианты по возрастанию времени прибытия.</response>
    [HttpGet("plan")]
    [ProducesResponseType<JourneyResponseDto>(200)]
    public async Task<IActionResult> Plan([FromQuery, Required] int fromStopId, [FromQuery, Required] int toStopId,
        CancellationToken ct, [FromQuery] string? time = null, [FromQuery] bool allowTransfers = true,
        [FromQuery] int limit = 5)
    {
        var request = new JourneyRequestDto(fromStopId, toStopId, time, allowTransfers, limit);
        return Ok(await planner.PlanAsync(request, ct));
    }
}
