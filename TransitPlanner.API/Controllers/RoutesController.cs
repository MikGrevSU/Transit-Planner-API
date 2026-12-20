using Microsoft.AspNetCore.Mvc;
using TransitPlanner.API.DTOs.Routes;
using TransitPlanner.API.DTOs.Schedules;
using TransitPlanner.API.Interfaces.Services;

namespace TransitPlanner.API.Controllers;

[ApiController]
[Route("api/routes")]
public class RoutesController(IRouteService service, IScheduleService schedules) : ControllerBase
{
    /// <summary>Получить ежедневное расписание направления с первой остановки.</summary>
    /// <remarks>Пример GET /api/routes/1/schedule. Время Алматы в формате HH:mm:ss.</remarks>
    /// <param name="id">Идентификатор направления, например 1.</param>
    /// <param name="ct">Отмена при отключении клиента.</param>
    /// <response code="200">Отправления по возрастанию времени или пустой массив.</response>
    [HttpGet("{id}/schedule")]
    [ProducesResponseType<List<ScheduleDto>>(200)]
    public async Task<IActionResult> GetSchedule(int id, CancellationToken ct)
    {
        return Ok(await schedules.ListByRouteAsync(id, ct));
    }

    /// <summary>Получить маршруты.</summary>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Массив записей, в том числе пустой.</response>
    [HttpGet]
    [ProducesResponseType<List<RouteDto>>(200)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return Ok(await service.ListAsync(ct));
    }

    /// <summary>Получить направление маршрута по идентификатору.</summary>
    /// <param name="id">Идентификатор записи.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Найденная запись.</response>
    [HttpGet("{id}")]
    [ProducesResponseType<RouteDto>(200)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        return Ok(await service.GetAsync(id, ct));
    }

    /// <summary>Добавить направление маршрута.</summary>
    /// <param name="input">Номер, название, направление и признак активности (по умолчанию true).</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="201">Созданная запись. Заголовок Location содержит её адрес.</response>
    [HttpPost]
    [ProducesResponseType<RouteDto>(201)]
    public async Task<IActionResult> Create([FromBody] CreateRouteDto input, CancellationToken ct)
    {
        var created = await service.CreateAsync(input, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Заменить направление маршрута.</summary>
    /// <param name="id">Идентификатор записи.</param>
    /// <param name="input">Номер, название, направление и признак активности (по умолчанию true).</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Обновлённая запись.</response>
    [HttpPut("{id}")]
    [ProducesResponseType<RouteDto>(200)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateRouteDto input, CancellationToken ct)
    {
        return Ok(await service.UpdateAsync(id, input, ct));
    }

    /// <summary>Удалить направление маршрута вместе с позициями и отправлениями.</summary>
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
