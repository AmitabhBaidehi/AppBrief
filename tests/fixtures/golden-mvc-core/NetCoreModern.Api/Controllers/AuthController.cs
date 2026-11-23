using Microsoft.AspNetCore.Mvc;
namespace NetCoreModern.Api.Controllers;
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    [HttpPost("login")]
    public IActionResult Login() => Ok();
}
