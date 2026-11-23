using System.Web.Mvc;
namespace MvcClassic.Web.Controllers
{
    [Authorize(Roles = "Customer")]
    public class OrdersController : Controller
    {
        [HttpGet]
        public ActionResult History() => View();
        [HttpPost]
        public ActionResult Checkout() => View();
    }
}
