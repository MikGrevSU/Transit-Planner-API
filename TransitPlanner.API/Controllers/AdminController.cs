using Microsoft.AspNetCore.Mvc;

namespace TransitPlanner.API.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    /// <summary>Проверить X-API-Key без изменения данных и создания сессии.</summary>
    /// <response code="204">Ключ принят. Для каждого изменения передавайте его снова.</response>
    [HttpPost("verify")]
    [ProducesResponseType(204)]
    public IActionResult Verify() => NoContent();
}
