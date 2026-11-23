using Microsoft.AspNetCore.Mvc;
namespace NetCoreModern.Api.Controllers;
[ApiController]
[Route("api/settings")]
public class SettingsController : ControllerBase
{
    [HttpGet("info")]
    public IActionResult Info() => Ok();
}
