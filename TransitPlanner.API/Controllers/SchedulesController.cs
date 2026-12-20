using Microsoft.AspNetCore.Mvc;
using TransitPlanner.API.DTOs.Schedules;
using TransitPlanner.API.Interfaces.Services;

namespace TransitPlanner.API.Controllers;

[ApiController]
[Route("api/schedules")]
public class SchedulesController(IScheduleService service) : ControllerBase
{
    /// <summary>Получить ежедневные отправления.</summary>
    /// <param name="routeId">Необязательный фильтр по направлению маршрута.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Массив записей, в том числе пустой.</response>
    [HttpGet]
    [ProducesResponseType<List<ScheduleDto>>(200)]
    public async Task<IActionResult> GetAll([FromQuery] int? routeId, CancellationToken ct)
    {
        return Ok(await service.ListAsync(routeId, ct));
    }

    /// <summary>Получить отправление по идентификатору.</summary>
    /// <param name="id">Идентификатор записи.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Найденная запись.</response>
    [HttpGet("{id}")]
    [ProducesResponseType<ScheduleDto>(200)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        return Ok(await service.GetAsync(id, ct));
    }

    /// <summary>Добавить отправление.</summary>
    /// <param name="input">Идентификатор маршрута и местное время отправления с первой остановки в формате ЧЧ:ММ:СС.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="201">Созданная запись. Заголовок Location содержит её адрес.</response>
    [HttpPost]
    [ProducesResponseType<ScheduleDto>(201)]
    public async Task<IActionResult> Create([FromBody] CreateScheduleDto input, CancellationToken ct)
    {
        var created = await service.CreateAsync(input, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Заменить отправление.</summary>
    /// <param name="id">Идентификатор записи.</param>
    /// <param name="input">Идентификатор маршрута и местное время отправления с первой остановки в формате ЧЧ:ММ:СС.</param>
    /// <param name="ct">Отмена операции при отключении клиента.</param>
    /// <response code="200">Обновлённая запись.</response>
    [HttpPut("{id}")]
    [ProducesResponseType<ScheduleDto>(200)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateScheduleDto input, CancellationToken ct)
    {
        return Ok(await service.UpdateAsync(id, input, ct));
    }

    /// <summary>Удалить отправление.</summary>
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
