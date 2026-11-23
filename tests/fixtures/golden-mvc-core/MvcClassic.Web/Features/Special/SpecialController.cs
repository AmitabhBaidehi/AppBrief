using System.Web.Mvc;
namespace MvcClassic.Web.Features.Special
{
    public abstract class AbstractBaseController : Controller { }
    public class GenericBaseController<T> : Controller { }
    [NonController]
    public class NotAController : Controller { }
    public class SpecialController : AbstractBaseController
    {
        [HttpGet]
        public ActionResult Run() => View();
    }
}
