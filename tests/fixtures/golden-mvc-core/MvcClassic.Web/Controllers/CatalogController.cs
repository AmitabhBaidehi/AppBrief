using System.Web.Mvc;
namespace MvcClassic.Web.Controllers
{
    [RoutePrefix("shop")]
    public class CatalogController : Controller
    {
        [Route("products")]
        [HttpGet]
        public ActionResult List() => View();
        [Route("item/{id:int}")]
        [HttpGet]
        public ActionResult Details(int id) => View();
    }
}
