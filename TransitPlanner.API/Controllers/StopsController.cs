using Microsoft.AspNetCore.Mvc;
using TransitPlanner.API.DTOs.Stops;
using TransitPlanner.API.DTOs.Journeys;
using TransitPlanner.API.DTOs.Routes;
using TransitPlanner.API.Interfaces.Services;

namespace TransitPlanner.API.Controllers;

[ApiController]
[Route("api/stops")]
public class StopsController(IStopService service, IRouteService routes, IJourneyPlannerService planner) : ControllerBase
{
    /// <summary>Найти ближайшие отправления за следующие сутки без конечных позиций.</summary>
    /// <remarks>Пример GET /api/stops/1/departures?time=09:00&amp;limit=5. Время посадки в ISO 8601 со смещением Алматы.</remarks>
    /// <param name="id">Идентификатор остановки, например 1.</param>
    /// <param name="ct">Отмена при отключении клиента.</param>
    /// <param name="time">Время в Алматы, HH:mm, например 09:00. По умолчанию сейчас.</param>
    /// <param name="limit">Количество отправлений от 1 до 20, по умолчанию 5.</param>
    /// <response code="200">Ближайшие отправления активных направлений и ожидание в минутах.</response>
    [HttpGet("{id}/departures")]
    [ProducesResponseType<List<DepartureDto>>(200)]
    public async Task<IActionResult> Departures(int id, CancellationToken ct,
        [FromQuery] string? time = null, [FromQuery] int limit = 5)
    {
        return Ok(await planner.DeparturesAsync(id, time, limit, ct));
    }

    /// <summary>Получить направления, проходящие через остановку.</summary>
    /// <remarks>Пример GET /api/stops/1/routes. Включены отключённые направления с isActive=false.</remarks>
    /// <param name="id">Идентификатор остановки, например 1.</param>
    /// <param name="ct">Отмена при отключении клиента.</param>
    /// <response code="200">Список направлений без повторов.</response>
    [HttpGet("{id}/routes")]
    [ProducesResponseType<List<RouteDto>>(200)]
    public async Task<IActionResult> GetRoutes(int id, CancellationToken ct)
    {
        return Ok(await routes.ListByStopAsync(id, ct));
    }

    /// <summary>Получить остановки.</summary>
    /// <param name="search">Часть названия без учёта регистра.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Массив записей, в том числе пустой.</response>
    [HttpGet]
    [ProducesResponseType<List<StopDto>>(200)]
    public async Task<IActionResult> GetAll([FromQuery] string? search, CancellationToken ct)
    {
        return Ok(await service.ListAsync(search, ct));
    }

    /// <summary>Получить остановку по идентификатору.</summary>
    /// <param name="id">Идентификатор записи.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Найденная запись.</response>
    [HttpGet("{id}")]
    [ProducesResponseType<StopDto>(200)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        return Ok(await service.GetAsync(id, ct));
    }

    /// <summary>Добавить остановку.</summary>
    /// <param name="input">Название и необязательные широта и долгота.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="201">Созданная запись. Заголовок Location содержит её адрес.</response>
    [HttpPost]
    [ProducesResponseType<StopDto>(201)]
    public async Task<IActionResult> Create([FromBody] CreateStopDto input, CancellationToken ct)
    {
        var created = await service.CreateAsync(input, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Заменить остановку.</summary>
    /// <param name="id">Идентификатор записи.</param>
    /// <param name="input">Название и необязательные широта и долгота.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Обновлённая запись.</response>
    [HttpPut("{id}")]
    [ProducesResponseType<StopDto>(200)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateStopDto input, CancellationToken ct)
    {
        return Ok(await service.UpdateAsync(id, input, ct));
    }

    /// <summary>Удалить остановку.</summary>
    /// <param name="id">Идентификатор записи.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="204">Запись удалена. Ответ без тела.</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
