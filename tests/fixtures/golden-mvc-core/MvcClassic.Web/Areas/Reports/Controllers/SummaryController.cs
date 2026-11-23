using System.Web.Mvc;
namespace MvcClassic.Web.Areas.Reports.Controllers
{
    public class SummaryController : Controller
    {
        [HttpGet]
        public ActionResult Monthly() => View();
    }
}
