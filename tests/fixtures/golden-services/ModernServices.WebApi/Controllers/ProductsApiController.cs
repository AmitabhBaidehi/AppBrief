using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Web.Http;

namespace ModernServices.WebApi.Controllers
{
    [RoutePrefix("api/v1/products")]
    public class ProductsApiController : ApiController
    {
        [HttpGet]
        [Route("")]
        public IEnumerable<string> GetAll()
        {
            return new[] { "Widget", "Gadget" };
        }

        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            if (id <= 0) return BadRequest();
            return Ok(new { Id = id, Name = "Widget" });
        }

        [HttpPost]
        [Route("")]
        public HttpResponseMessage Create([FromBody] string name)
        {
            return Request.CreateResponse(HttpStatusCode.Created, name);
        }

        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            return StatusCode(HttpStatusCode.NoContent);
        }
    }
}
