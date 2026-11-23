using System.Web.Mvc;
namespace MvcClassic.Web.Filters
{
    public class AuditLogFilterAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext) { }
    }
    public class RequireApiKeyAttribute : AuthorizeAttribute
    {
        public string HeaderName { get; set; } = "X-Api-Key";
    }
}
