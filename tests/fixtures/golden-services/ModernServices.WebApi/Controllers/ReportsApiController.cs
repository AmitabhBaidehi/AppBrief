using System.Web.Http;

namespace ModernServices.WebApi.Controllers
{
    public class ReportsApiController : ApiController
    {
        public IHttpActionResult Get()
        {
            return Ok();
        }

        public IHttpActionResult Post([FromBody] string title)
        {
            return Ok();
        }
    }
}
