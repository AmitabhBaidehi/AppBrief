using System.Web.Http;

namespace ModernServices.WebApi.Controllers
{
    [RoutePrefix("api/invoices")]
    public class InvoicesApiController : ApiController
    {
        [HttpGet]
        [Route("pending")]
        public IHttpActionResult GetPending()
        {
            return Ok();
        }

        [HttpPost]
        [Route("{id}/pay")]
        public IHttpActionResult Pay(int id)
        {
            return Ok();
        }
    }
}
