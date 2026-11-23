using Microsoft.AspNetCore.Mvc;
namespace NetCoreModern.Api.Controllers;
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    [HttpGet]
    public IActionResult GetUsers() => Ok();
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) => Ok(await Task.FromResult(id));
    [HttpPost]
    public IActionResult CreateUser([FromBody] CreateUserRequest req) => Created("", req);
}
public record CreateUserRequest(string Email, string Name);
