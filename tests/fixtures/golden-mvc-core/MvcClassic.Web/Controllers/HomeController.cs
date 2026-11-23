using System.Web.Mvc;
namespace MvcClassic.Web.Controllers
{
    public class HomeController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Index() => View();
        [HttpGet]
        public ActionResult About() => View();
        [HttpGet]
        public ActionResult Contact() => View();
    }
}
