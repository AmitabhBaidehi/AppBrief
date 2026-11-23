using System.Web.Mvc;
namespace MvcClassic.Web.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public ActionResult Login() => View();
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string username, string password) => RedirectToAction("Index", "Home");
        [HttpGet]
        public ActionResult Register() => View();
    }
}
