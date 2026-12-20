using Microsoft.AspNetCore.Mvc;
using TransitPlanner.API.DTOs.RouteStops;
using TransitPlanner.API.Interfaces.Services;

namespace TransitPlanner.API.Controllers;

[ApiController]
[Route("api/routes/{routeId}/stops")]
public class RouteStopsController(IRouteStopService service) : ControllerBase
{
    /// <summary>Получить остановки маршрута по порядку движения.</summary>
    /// <param name="routeId">Идентификатор направления маршрута.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Массив записей, в том числе пустой.</response>
    [HttpGet]
    [ProducesResponseType<List<RouteStopDto>>(200)]
    public async Task<IActionResult> GetAll(int routeId, CancellationToken ct)
    {
        return Ok(await service.ListAsync(routeId, ct));
    }

    /// <summary>Получить позицию на маршруте по идентификатору.</summary>
    /// <param name="routeId">Идентификатор направления маршрута.</param>
    /// <param name="id">Идентификатор записи RouteStop на этом маршруте.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Найденная запись.</response>
    [HttpGet("{id}")]
    [ProducesResponseType<RouteStopDto>(200)]
    public async Task<IActionResult> GetById(int routeId, int id, CancellationToken ct)
    {
        return Ok(await service.GetAsync(routeId, id, ct));
    }

    /// <summary>Добавить позицию на маршруте.</summary>
    /// <param name="routeId">Идентификатор направления маршрута.</param>
    /// <param name="input">Идентификатор остановки, позиция от 1 и минуты от начала. Для позиции 1 укажите 0 минут.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="201">Созданная запись. Заголовок Location содержит её адрес.</response>
    [HttpPost]
    [ProducesResponseType<RouteStopDto>(201)]
    public async Task<IActionResult> Create(int routeId, [FromBody] CreateRouteStopDto input, CancellationToken ct)
    {
        var created = await service.CreateAsync(routeId, input, ct);
        return CreatedAtAction(nameof(GetById), new { routeId, id = created.Id }, created);
    }

    /// <summary>Заменить позицию на маршруте.</summary>
    /// <param name="routeId">Идентификатор направления маршрута.</param>
    /// <param name="id">Идентификатор записи RouteStop на этом маршруте.</param>
    /// <param name="input">Идентификатор остановки, позиция от 1 и минуты от начала. Для позиции 1 укажите 0 минут.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Обновлённая запись.</response>
    [HttpPut("{id}")]
    [ProducesResponseType<RouteStopDto>(200)]
    public async Task<IActionResult> Update(int routeId, int id, [FromBody] UpdateRouteStopDto input, CancellationToken ct)
    {
        return Ok(await service.UpdateAsync(routeId, id, input, ct));
    }

    /// <summary>Удалить позицию на маршруте.</summary>
    /// <param name="routeId">Идентификатор направления маршрута.</param>
    /// <param name="id">Идентификатор записи RouteStop на этом маршруте.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="204">Запись удалена. Ответ без тела.</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(int routeId, int id, CancellationToken ct)
    {
        await service.DeleteAsync(routeId, id, ct);
        return NoContent();
    }
}
