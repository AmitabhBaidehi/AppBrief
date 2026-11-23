using System.Web.Mvc;
namespace MvcClassic.Web.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin,SuperUser")]
    public class DashboardController : Controller
    {
        [HttpGet]
        public ActionResult Index() => View();
        [HttpPost]
        public ActionResult PurgeCache() => Json(new { success = true });
        [NonAction]
        public void HelperMethod() { }
    }
}
