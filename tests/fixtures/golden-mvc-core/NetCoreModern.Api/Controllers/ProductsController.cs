using Microsoft.AspNetCore.Mvc;
namespace NetCoreModern.Api.Controllers;
[ApiController]
[Route("api/v1/products")]
public class ProductsController : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll() => Ok();
    [HttpDelete("{id}")]
    public IActionResult Delete(int id) => NoContent();
}
