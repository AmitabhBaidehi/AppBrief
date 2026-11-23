import os
import sys
import json
import hashlib

class LineCountingWriter:
    def __init__(self):
        self.lines = []

    def write_line(self, line=""):
        self.lines.append(line)
        return len(self.lines)

    def current_line(self):
        return len(self.lines)

    def get_content(self, crlf=False):
        nl = "\r\n" if crlf else "\n"
        content = nl.join(self.lines)
        if self.lines:
            content += nl
        return content

def generate_golden_mvc_core(target_dir):
    os.makedirs(target_dir, exist_ok=True)

    oracle = {
        "projects": [],
        "files": [],
        "controllers": [],
        "actions": [],
        "areas": [],
        "filters": [],
        "razor_views": [],
        "view_links": [],
        "di_registrations": [],
        "pipeline_middlewares": [],
        "razor_pages": [],
        "planted_secrets": [],
        "coverage_items": []
    }

    # Project 1: MvcClassic.Web (MVC 5, net48, old csproj)
    p1_dir = os.path.join(target_dir, "MvcClassic.Web")
    os.makedirs(p1_dir, exist_ok=True)
    oracle["projects"].append({
        "name": "MvcClassic.Web",
        "style": "old",
        "target_framework": "net48",
        "path": "MvcClassic.Web/MvcClassic.Web.csproj"
    })

    # csproj
    w = LineCountingWriter()
    w.write_line('<?xml version="1.0" encoding="utf-8"?>')
    w.write_line('<Project ToolsVersion="12.0" DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">')
    w.write_line('  <PropertyGroup>')
    w.write_line('    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>')
    w.write_line('    <OutputType>Library</OutputType>')
    w.write_line('    <AssemblyName>MvcClassic.Web</AssemblyName>')
    w.write_line('  </PropertyGroup>')
    w.write_line('  <ItemGroup>')
    w.write_line('    <Reference Include="System" />')
    w.write_line('    <Reference Include="System.Web" />')
    w.write_line('    <Reference Include="System.Web.Mvc" />')
    w.write_line('  </ItemGroup>')
    w.write_line('</Project>')
    with open(os.path.join(p1_dir, "MvcClassic.Web.csproj"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))

    # Global.asax & RouteConfig & FilterConfig
    app_start = os.path.join(p1_dir, "App_Start")
    os.makedirs(app_start, exist_ok=True)

    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('using System.Web.Routing;')
    w.write_line('namespace MvcClassic.Web')
    w.write_line('{')
    w.write_line('    public class RouteConfig')
    w.write_line('    {')
    w.write_line('        public static void RegisterRoutes(RouteCollection routes)')
    w.write_line('        {')
    w.write_line('            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");')
    w.write_line('            routes.MapMvcAttributeRoutes();')
    l_conv = w.write_line('            routes.MapRoute("Default", "{controller}/{action}/{id}", new { controller = "Home", action = "Index", id = UrlParameter.Optional });')
    w.write_line('        }')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(app_start, "RouteConfig.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/App_Start/RouteConfig.cs", "lines": len(w.lines)})

    # FilterConfig
    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web')
    w.write_line('{')
    w.write_line('    public class FilterConfig')
    w.write_line('    {')
    w.write_line('        public static void RegisterGlobalFilters(GlobalFilterCollection filters)')
    w.write_line('        {')
    l_flt = w.write_line('            filters.Add(new HandleErrorAttribute());')
    w.write_line('        }')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(app_start, "FilterConfig.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/App_Start/FilterConfig.cs", "lines": len(w.lines)})
    oracle["filters"].append({
        "filter_name": "HandleErrorAttribute",
        "scope": "Global",
        "file": "MvcClassic.Web/App_Start/FilterConfig.cs",
        "line": l_flt
    })

    # Custom Filters
    filters_dir = os.path.join(p1_dir, "Filters")
    os.makedirs(filters_dir, exist_ok=True)
    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Filters')
    w.write_line('{')
    w.write_line('    public class AuditLogFilterAttribute : ActionFilterAttribute')
    w.write_line('    {')
    w.write_line('        public override void OnActionExecuting(ActionExecutingContext filterContext) { }')
    w.write_line('    }')
    w.write_line('    public class RequireApiKeyAttribute : AuthorizeAttribute')
    w.write_line('    {')
    w.write_line('        public string HeaderName { get; set; } = "X-Api-Key";')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(filters_dir, "CustomFilters.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Filters/CustomFilters.cs", "lines": len(w.lines)})

    # Unity DI Registrations
    w = LineCountingWriter()
    w.write_line('using MvcClassic.Web.Services;')
    w.write_line('namespace MvcClassic.Web')
    w.write_line('{')
    w.write_line('    public class UnityConfig')
    w.write_line('    {')
    w.write_line('        public static void RegisterComponents()')
    w.write_line('        {')
    l_di1 = w.write_line('            container.RegisterType<IOrderService, OrderService>();')
    l_di2 = w.write_line('            container.RegisterType<ICustomerService, CustomerService>();')
    w.write_line('        }')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(app_start, "UnityConfig.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/App_Start/UnityConfig.cs", "lines": len(w.lines)})
    oracle["di_registrations"].append({
        "service_type": "IOrderService",
        "implementation_type": "OrderService",
        "lifetime": "Transient",
        "pattern": "UnityRegisterType",
        "file": "MvcClassic.Web/App_Start/UnityConfig.cs",
        "line": l_di1
    })
    oracle["di_registrations"].append({
        "service_type": "ICustomerService",
        "implementation_type": "CustomerService",
        "lifetime": "Transient",
        "pattern": "UnityRegisterType",
        "file": "MvcClassic.Web/App_Start/UnityConfig.cs",
        "line": l_di2
    })

    # Services
    srv_dir = os.path.join(p1_dir, "Services")
    os.makedirs(srv_dir, exist_ok=True)
    w = LineCountingWriter()
    w.write_line('namespace MvcClassic.Web.Services')
    w.write_line('{')
    w.write_line('    public interface IOrderService { void Process(); }')
    w.write_line('    public class OrderService : IOrderService { public void Process() { } }')
    w.write_line('    public interface ICustomerService { void Get(); }')
    w.write_line('    public class CustomerService : ICustomerService { public void Get() { } }')
    w.write_line('}')
    with open(os.path.join(srv_dir, "Services.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Services/Services.cs", "lines": len(w.lines)})

    # Areas: Admin and Reports
    admin_area = os.path.join(p1_dir, "Areas", "Admin")
    admin_ctrls = os.path.join(admin_area, "Controllers")
    os.makedirs(admin_ctrls, exist_ok=True)
    oracle["areas"].append({"name": "Admin", "path": "MvcClassic.Web/Areas/Admin"})

    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Areas.Admin')
    w.write_line('{')
    w.write_line('    public class AdminAreaRegistration : AreaRegistration')
    w.write_line('    {')
    w.write_line('        public override string AreaName => "Admin";')
    w.write_line('        public override void RegisterArea(AreaRegistrationContext context)')
    w.write_line('        {')
    w.write_line('            context.MapRoute("Admin_default", "Admin/{controller}/{action}/{id}", new { action = "Index", id = UrlParameter.Optional });')
    w.write_line('        }')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(admin_area, "AdminAreaRegistration.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Areas/Admin/AdminAreaRegistration.cs", "lines": len(w.lines)})

    # Admin Area Controller: DashboardController
    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Areas.Admin.Controllers')
    w.write_line('{')
    w.write_line('    [Authorize(Roles = "Admin,SuperUser")]')
    w.write_line('    public class DashboardController : Controller')
    w.write_line('    {')
    l_act1 = w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult Index() => View();')
    l_act2 = w.write_line('        [HttpPost]')
    w.write_line('        public ActionResult PurgeCache() => Json(new { success = true });')
    l_act3 = w.write_line('        [NonAction]')
    w.write_line('        public void HelperMethod() { }')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(admin_ctrls, "DashboardController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Areas/Admin/Controllers/DashboardController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({
        "name": "DashboardController",
        "area": "Admin",
        "route_prefix": "",
        "file": "MvcClassic.Web/Areas/Admin/Controllers/DashboardController.cs"
    })
    oracle["actions"].append({
        "controller": "DashboardController",
        "action": "Index",
        "http_verb": "GET",
        "route": "Admin/Dashboard/Index",
        "roles": ["Admin", "SuperUser"],
        "line": l_act1 + 1
    })
    oracle["actions"].append({
        "controller": "DashboardController",
        "action": "PurgeCache",
        "http_verb": "POST",
        "route": "Admin/Dashboard/PurgeCache",
        "roles": ["Admin", "SuperUser"],
        "line": l_act2 + 1
    })

    # Area 2: Reports
    reports_area = os.path.join(p1_dir, "Areas", "Reports")
    reports_ctrls = os.path.join(reports_area, "Controllers")
    os.makedirs(reports_ctrls, exist_ok=True)
    oracle["areas"].append({"name": "Reports", "path": "MvcClassic.Web/Areas/Reports"})

    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Areas.Reports.Controllers')
    w.write_line('{')
    w.write_line('    public class SummaryController : Controller')
    w.write_line('    {')
    l_act = w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult Monthly() => View();')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(reports_ctrls, "SummaryController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Areas/Reports/Controllers/SummaryController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({
        "name": "SummaryController",
        "area": "Reports",
        "route_prefix": "",
        "file": "MvcClassic.Web/Areas/Reports/Controllers/SummaryController.cs"
    })
    oracle["actions"].append({
        "controller": "SummaryController",
        "action": "Monthly",
        "http_verb": "GET",
        "route": "Reports/Summary/Monthly",
        "roles": [],
        "line": l_act + 1
    })

    # Main Controllers (4 controllers in Controllers/ folder)
    main_ctrls = os.path.join(p1_dir, "Controllers")
    os.makedirs(main_ctrls, exist_ok=True)

    # 1. HomeController (Index, About, Contact)
    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Controllers')
    w.write_line('{')
    w.write_line('    public class HomeController : Controller')
    w.write_line('    {')
    l_h1 = w.write_line('        [HttpGet]')
    w.write_line('        [AllowAnonymous]')
    w.write_line('        public ActionResult Index() => View();')
    l_h2 = w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult About() => View();')
    l_h3 = w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult Contact() => View();')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(main_ctrls, "HomeController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Controllers/HomeController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "HomeController", "area": None, "route_prefix": "", "file": "MvcClassic.Web/Controllers/HomeController.cs"})
    oracle["actions"].append({"controller": "HomeController", "action": "Index", "http_verb": "GET", "route": "Home/Index", "roles": [], "line": l_h1 + 2})
    oracle["actions"].append({"controller": "HomeController", "action": "About", "http_verb": "GET", "route": "Home/About", "roles": [], "line": l_h2 + 1})
    oracle["actions"].append({"controller": "HomeController", "action": "Contact", "http_verb": "GET", "route": "Home/Contact", "roles": [], "line": l_h3 + 1})

    # 2. AccountController (Login, Register)
    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Controllers')
    w.write_line('{')
    w.write_line('    public class AccountController : Controller')
    w.write_line('    {')
    l_a1 = w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult Login() => View();')
    l_a2 = w.write_line('        [HttpPost]')
    w.write_line('        [ValidateAntiForgeryToken]')
    w.write_line('        public ActionResult Login(string username, string password) => RedirectToAction("Index", "Home");')
    l_a3 = w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult Register() => View();')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(main_ctrls, "AccountController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Controllers/AccountController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "AccountController", "area": None, "route_prefix": "", "file": "MvcClassic.Web/Controllers/AccountController.cs"})
    oracle["actions"].append({"controller": "AccountController", "action": "Login", "http_verb": "GET", "route": "Account/Login", "roles": [], "line": l_a1 + 1})
    oracle["actions"].append({"controller": "AccountController", "action": "Login", "http_verb": "POST", "route": "Account/Login", "roles": [], "line": l_a2 + 2})
    oracle["actions"].append({"controller": "AccountController", "action": "Register", "http_verb": "GET", "route": "Account/Register", "roles": [], "line": l_a3 + 1})

    # 3. CatalogController (Attribute routing with RoutePrefix)
    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Controllers')
    w.write_line('{')
    w.write_line('    [RoutePrefix("shop")]')
    w.write_line('    public class CatalogController : Controller')
    w.write_line('    {')
    l_c1 = w.write_line('        [Route("products")]')
    w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult List() => View();')
    l_c2 = w.write_line('        [Route("item/{id:int}")]')
    w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult Details(int id) => View();')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(main_ctrls, "CatalogController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Controllers/CatalogController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "CatalogController", "area": None, "route_prefix": "shop", "file": "MvcClassic.Web/Controllers/CatalogController.cs"})
    oracle["actions"].append({"controller": "CatalogController", "action": "List", "http_verb": "GET", "route": "shop/products", "roles": [], "line": l_c1 + 2})
    oracle["actions"].append({"controller": "CatalogController", "action": "Details", "http_verb": "GET", "route": "shop/item/{id:int}", "roles": [], "line": l_c2 + 2})

    # 4. OrdersController
    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Controllers')
    w.write_line('{')
    w.write_line('    [Authorize(Roles = "Customer")]')
    w.write_line('    public class OrdersController : Controller')
    w.write_line('    {')
    l_o1 = w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult History() => View();')
    l_o2 = w.write_line('        [HttpPost]')
    w.write_line('        public ActionResult Checkout() => View();')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(main_ctrls, "OrdersController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Controllers/OrdersController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "OrdersController", "area": None, "route_prefix": "", "file": "MvcClassic.Web/Controllers/OrdersController.cs"})
    oracle["actions"].append({"controller": "OrdersController", "action": "History", "http_verb": "GET", "route": "Orders/History", "roles": ["Customer"], "line": l_o1 + 1})
    oracle["actions"].append({"controller": "OrdersController", "action": "Checkout", "http_verb": "POST", "route": "Orders/Checkout", "roles": ["Customer"], "line": l_o2 + 1})

    # Edge cases in controllers:
    # - Abstract controller base
    # - Generic controller base
    # - NonController attribute
    # - Controller in non-Controllers folder (Features/Special/SpecialController.cs)
    feat_dir = os.path.join(p1_dir, "Features", "Special")
    os.makedirs(feat_dir, exist_ok=True)
    w = LineCountingWriter()
    w.write_line('using System.Web.Mvc;')
    w.write_line('namespace MvcClassic.Web.Features.Special')
    w.write_line('{')
    w.write_line('    public abstract class AbstractBaseController : Controller { }')
    w.write_line('    public class GenericBaseController<T> : Controller { }')
    w.write_line('    [NonController]')
    w.write_line('    public class NotAController : Controller { }')
    w.write_line('    public class SpecialController : AbstractBaseController')
    w.write_line('    {')
    l_sp1 = w.write_line('        [HttpGet]')
    w.write_line('        public ActionResult Run() => View();')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(feat_dir, "SpecialController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Features/Special/SpecialController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "SpecialController", "area": None, "route_prefix": "", "file": "MvcClassic.Web/Features/Special/SpecialController.cs"})
    oracle["actions"].append({"controller": "SpecialController", "action": "Run", "http_verb": "GET", "route": "Special/Run", "roles": [], "line": l_sp1 + 1})

    # Razor Views (.cshtml) in MvcClassic.Web
    views_home = os.path.join(p1_dir, "Views", "Home")
    os.makedirs(views_home, exist_ok=True)

    w = LineCountingWriter()
    w.write_line('@model MvcClassic.Web.Models.HomeViewModel')
    w.write_line('@{')
    w.write_line('    Layout = "~/Views/Shared/_Layout.cshtml";')
    w.write_line('}')
    w.write_line('<h2>@Model.Title</h2>')
    l_link1 = w.write_line('@Html.ActionLink("Catalog", "List", "Catalog")')
    l_link2 = w.write_line('@Html.ActionLink("NonExisting", "DoesNotExist", "Home")') # broken link
    l_part = w.write_line('@Html.Partial("_PromoBanner")')
    with open(os.path.join(views_home, "Index.cshtml"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Views/Home/Index.cshtml", "lines": len(w.lines)})
    oracle["razor_views"].append({
        "path": "MvcClassic.Web/Views/Home/Index.cshtml",
        "model_type": "MvcClassic.Web.Models.HomeViewModel",
        "layout": "~/Views/Shared/_Layout.cshtml"
    })
    oracle["view_links"].append({
        "file": "MvcClassic.Web/Views/Home/Index.cshtml",
        "action": "List",
        "controller": "Catalog",
        "line": l_link1,
        "is_broken": False
    })
    oracle["view_links"].append({
        "file": "MvcClassic.Web/Views/Home/Index.cshtml",
        "action": "DoesNotExist",
        "controller": "Home",
        "line": l_link2,
        "is_broken": True
    })

    # Orphan view with no controller
    views_orphan = os.path.join(p1_dir, "Views", "Orphan")
    os.makedirs(views_orphan, exist_ok=True)
    w = LineCountingWriter()
    w.write_line('<h3>Orphan View</h3>')
    with open(os.path.join(views_orphan, "Lonely.cshtml"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Views/Orphan/Lonely.cshtml", "lines": len(w.lines)})
    oracle["razor_views"].append({
        "path": "MvcClassic.Web/Views/Orphan/Lonely.cshtml",
        "model_type": None,
        "layout": None
    })

    # Models
    models_dir = os.path.join(p1_dir, "Models")
    os.makedirs(models_dir, exist_ok=True)
    w = LineCountingWriter()
    w.write_line('namespace MvcClassic.Web.Models')
    w.write_line('{')
    w.write_line('    public class HomeViewModel { public string Title { get; set; } = "Home"; }')
    w.write_line('}')
    with open(os.path.join(models_dir, "HomeViewModel.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "MvcClassic.Web/Models/HomeViewModel.cs", "lines": len(w.lines)})


    # ------------------------------------------------------------------
    # Project 2: NetCoreModern.Api (ASP.NET Core 8, Minimal APIs, ApiController)
    # ------------------------------------------------------------------
    p2_dir = os.path.join(target_dir, "NetCoreModern.Api")
    os.makedirs(p2_dir, exist_ok=True)
    oracle["projects"].append({
        "name": "NetCoreModern.Api",
        "style": "sdk",
        "target_framework": "net8.0",
        "path": "NetCoreModern.Api/NetCoreModern.Api.csproj"
    })

    w = LineCountingWriter()
    w.write_line('<Project Sdk="Microsoft.NET.Sdk.Web">')
    w.write_line('  <PropertyGroup>')
    w.write_line('    <TargetFramework>net8.0</TargetFramework>')
    w.write_line('    <Nullable>enable</Nullable>')
    w.write_line('    <ImplicitUsings>enable</ImplicitUsings>')
    w.write_line('  </PropertyGroup>')
    w.write_line('</Project>')
    with open(os.path.join(p2_dir, "NetCoreModern.Api.csproj"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))

    # Program.cs with DI, Middleware pipeline in order, and Minimal APIs
    w = LineCountingWriter()
    w.write_line('var builder = WebApplication.CreateBuilder(args);')
    l_di_s = w.write_line('builder.Services.AddScoped<ITokenService, TokenService>();')
    l_di_t = w.write_line('builder.Services.AddTransient<IEmailSender, EmailSender>();')
    l_di_sing = w.write_line('builder.Services.AddSingleton<ICacheManager, CacheManager>();')
    l_di_db = w.write_line('builder.Services.AddDbContext<AppDbContext>();')
    w.write_line('builder.Services.AddControllers();')
    w.write_line('builder.Services.AddRazorPages();')
    w.write_line('var app = builder.Build();')
    l_m1 = w.write_line('app.UseRouting();')
    l_m2 = w.write_line('app.UseAuthentication();')
    l_m3 = w.write_line('app.UseAuthorization();')
    l_m4 = w.write_line('app.UseMiddleware<CustomAuditMiddleware>();')
    l_m5 = w.write_line('app.MapControllers();')
    l_m6 = w.write_line('app.MapRazorPages();')
    l_min1 = w.write_line('app.MapGet("/api/health", () => Results.Ok(new { status = "Healthy" }));')
    l_min2 = w.write_line('app.MapPost("/api/echo", (string msg) => Results.Ok(msg));')
    w.write_line('app.Run();')
    with open(os.path.join(p2_dir, "Program.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "NetCoreModern.Api/Program.cs", "lines": len(w.lines)})

    oracle["di_registrations"].append({"service_type": "ITokenService", "implementation_type": "TokenService", "lifetime": "Scoped", "pattern": "AddScoped", "file": "NetCoreModern.Api/Program.cs", "line": l_di_s})
    oracle["di_registrations"].append({"service_type": "IEmailSender", "implementation_type": "EmailSender", "lifetime": "Transient", "pattern": "AddTransient", "file": "NetCoreModern.Api/Program.cs", "line": l_di_t})
    oracle["di_registrations"].append({"service_type": "ICacheManager", "implementation_type": "CacheManager", "lifetime": "Singleton", "pattern": "AddSingleton", "file": "NetCoreModern.Api/Program.cs", "line": l_di_sing})
    oracle["di_registrations"].append({"service_type": "AppDbContext", "implementation_type": "AppDbContext", "lifetime": "Scoped", "pattern": "AddDbContext", "file": "NetCoreModern.Api/Program.cs", "line": l_di_db})

    oracle["pipeline_middlewares"].extend([
        {"middleware": "UseRouting", "order": 1, "line": l_m1},
        {"middleware": "UseAuthentication", "order": 2, "line": l_m2},
        {"middleware": "UseAuthorization", "order": 3, "line": l_m3},
        {"middleware": "CustomAuditMiddleware", "order": 4, "line": l_m4},
        {"middleware": "MapControllers", "order": 5, "line": l_m5},
        {"middleware": "MapRazorPages", "order": 6, "line": l_m6}
    ])

    oracle["actions"].append({"controller": "MinimalApi", "action": "MapGet", "http_verb": "GET", "route": "/api/health", "roles": [], "line": l_min1})
    oracle["actions"].append({"controller": "MinimalApi", "action": "MapPost", "http_verb": "POST", "route": "/api/echo", "roles": [], "line": l_min2})

    # Controllers in Core (4 ApiControllers)
    core_ctrls = os.path.join(p2_dir, "Controllers")
    os.makedirs(core_ctrls, exist_ok=True)

    # 1. UsersApiController
    w = LineCountingWriter()
    w.write_line('using Microsoft.AspNetCore.Mvc;')
    w.write_line('namespace NetCoreModern.Api.Controllers;')
    w.write_line('[ApiController]')
    w.write_line('[Route("api/[controller]")]')
    w.write_line('public class UsersController : ControllerBase')
    w.write_line('{')
    l_u1 = w.write_line('    [HttpGet]')
    w.write_line('    public IActionResult GetUsers() => Ok();')
    l_u2 = w.write_line('    [HttpGet("{id:int}")]')
    w.write_line('    public async Task<IActionResult> GetById(int id) => Ok(await Task.FromResult(id));')
    l_u3 = w.write_line('    [HttpPost]')
    w.write_line('    public IActionResult CreateUser([FromBody] CreateUserRequest req) => Created("", req);')
    w.write_line('}')
    w.write_line('public record CreateUserRequest(string Email, string Name);')
    with open(os.path.join(core_ctrls, "UsersController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "NetCoreModern.Api/Controllers/UsersController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "UsersController", "area": None, "route_prefix": "api/[controller]", "file": "NetCoreModern.Api/Controllers/UsersController.cs"})
    oracle["actions"].append({"controller": "UsersController", "action": "GetUsers", "http_verb": "GET", "route": "api/users", "roles": [], "line": l_u1 + 1})
    oracle["actions"].append({"controller": "UsersController", "action": "GetById", "http_verb": "GET", "route": "api/users/{id:int}", "roles": [], "line": l_u2 + 1})
    oracle["actions"].append({"controller": "UsersController", "action": "CreateUser", "http_verb": "POST", "route": "api/users", "roles": [], "line": l_u3 + 1})

    # 2. ProductsApiController
    w = LineCountingWriter()
    w.write_line('using Microsoft.AspNetCore.Mvc;')
    w.write_line('namespace NetCoreModern.Api.Controllers;')
    w.write_line('[ApiController]')
    w.write_line('[Route("api/v1/products")]')
    w.write_line('public class ProductsController : ControllerBase')
    w.write_line('{')
    l_p1 = w.write_line('    [HttpGet]')
    w.write_line('    public IActionResult GetAll() => Ok();')
    l_p2 = w.write_line('    [HttpDelete("{id}")]')
    w.write_line('    public IActionResult Delete(int id) => NoContent();')
    w.write_line('}')
    with open(os.path.join(core_ctrls, "ProductsController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "NetCoreModern.Api/Controllers/ProductsController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "ProductsController", "area": None, "route_prefix": "api/v1/products", "file": "NetCoreModern.Api/Controllers/ProductsController.cs"})
    oracle["actions"].append({"controller": "ProductsController", "action": "GetAll", "http_verb": "GET", "route": "api/v1/products", "roles": [], "line": l_p1 + 1})
    oracle["actions"].append({"controller": "ProductsController", "action": "Delete", "http_verb": "DELETE", "route": "api/v1/products/{id}", "roles": [], "line": l_p2 + 1})

    # 3. AuthApiController
    w = LineCountingWriter()
    w.write_line('using Microsoft.AspNetCore.Mvc;')
    w.write_line('namespace NetCoreModern.Api.Controllers;')
    w.write_line('[ApiController]')
    w.write_line('[Route("api/auth")]')
    w.write_line('public class AuthController : ControllerBase')
    w.write_line('{')
    l_au1 = w.write_line('    [HttpPost("login")]')
    w.write_line('    public IActionResult Login() => Ok();')
    w.write_line('}')
    with open(os.path.join(core_ctrls, "AuthController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "NetCoreModern.Api/Controllers/AuthController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "AuthController", "area": None, "route_prefix": "api/auth", "file": "NetCoreModern.Api/Controllers/AuthController.cs"})
    oracle["actions"].append({"controller": "AuthController", "action": "Login", "http_verb": "POST", "route": "api/auth/login", "roles": [], "line": l_au1 + 1})

    # 4. SettingsApiController
    w = LineCountingWriter()
    w.write_line('using Microsoft.AspNetCore.Mvc;')
    w.write_line('namespace NetCoreModern.Api.Controllers;')
    w.write_line('[ApiController]')
    w.write_line('[Route("api/settings")]')
    w.write_line('public class SettingsController : ControllerBase')
    w.write_line('{')
    l_s1 = w.write_line('    [HttpGet("info")]')
    w.write_line('    public IActionResult Info() => Ok();')
    w.write_line('}')
    with open(os.path.join(core_ctrls, "SettingsController.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "NetCoreModern.Api/Controllers/SettingsController.cs", "lines": len(w.lines)})
    oracle["controllers"].append({"name": "SettingsController", "area": None, "route_prefix": "api/settings", "file": "NetCoreModern.Api/Controllers/SettingsController.cs"})
    oracle["actions"].append({"controller": "SettingsController", "action": "Info", "http_verb": "GET", "route": "api/settings/info", "roles": [], "line": l_s1 + 1})

    # Razor Pages (2 pages: Index and Privacy)
    pages_dir = os.path.join(p2_dir, "Pages")
    os.makedirs(pages_dir, exist_ok=True)

    w = LineCountingWriter()
    w.write_line('@page')
    w.write_line('@model NetCoreModern.Api.Pages.IndexModel')
    w.write_line('<h1>Welcome</h1>')
    with open(os.path.join(pages_dir, "Index.cshtml"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "NetCoreModern.Api/Pages/Index.cshtml", "lines": len(w.lines)})
    oracle["razor_pages"].append({"route": "/Index", "file": "NetCoreModern.Api/Pages/Index.cshtml", "model_class": "IndexModel"})

    w = LineCountingWriter()
    w.write_line('using Microsoft.AspNetCore.Mvc.RazorPages;')
    w.write_line('namespace NetCoreModern.Api.Pages;')
    w.write_line('public class IndexModel : PageModel')
    w.write_line('{')
    w.write_line('    public void OnGet() { }')
    w.write_line('}')
    with open(os.path.join(pages_dir, "Index.cshtml.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "NetCoreModern.Api/Pages/Index.cshtml.cs", "lines": len(w.lines)})

    # Appsettings.json with 3 planted fake secrets
    appsettings = {
        "Logging": { "LogLevel": { "Default": "Information" } },
        "ConnectionStrings": {
            "DefaultConnection": "Server=tcp:db.netcore.internal;Database=Shop;User Id=usr;Password=FAKE_CORE_DB_SECRET_111;"
        },
        "JwtSettings": {
            "Secret": "FAKE_JWT_SECRET_SIGNING_KEY_222",
            "Issuer": "https://auth.netcore.internal"
        },
        "ExternalApiKey": "FAKE_EXTERNAL_PAYMENT_KEY_333"
    }
    with open(os.path.join(p2_dir, "appsettings.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(appsettings, f, indent=2)

    oracle["planted_secrets"].append({"id": "SEC-CORE-01", "type": "connection_string", "file": "NetCoreModern.Api/appsettings.json", "raw_value": "FAKE_CORE_DB_SECRET_111", "line": 8})
    oracle["planted_secrets"].append({"id": "SEC-CORE-02", "type": "jwt_secret", "file": "NetCoreModern.Api/appsettings.json", "raw_value": "FAKE_JWT_SECRET_SIGNING_KEY_222", "line": 11})
    oracle["planted_secrets"].append({"id": "SEC-CORE-03", "type": "api_key", "file": "NetCoreModern.Api/appsettings.json", "raw_value": "FAKE_EXTERNAL_PAYMENT_KEY_333", "line": 14})

    # Supporting types (DbContext, Services)
    w = LineCountingWriter()
    w.write_line('namespace NetCoreModern.Api;')
    w.write_line('public interface ITokenService { }')
    w.write_line('public class TokenService : ITokenService { }')
    w.write_line('public interface IEmailSender { }')
    w.write_line('public class EmailSender : IEmailSender { }')
    w.write_line('public interface ICacheManager { }')
    w.write_line('public class CacheManager : ICacheManager { }')
    w.write_line('public class AppDbContext { }')
    w.write_line('public class CustomAuditMiddleware { public CustomAuditMiddleware(RequestDelegate next) {} public async Task InvokeAsync(HttpContext context) {} }')
    with open(os.path.join(p2_dir, "Infrastructure.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "NetCoreModern.Api/Infrastructure.cs", "lines": len(w.lines)})


    # ------------------------------------------------------------------
    # Project 3: LegacyStartup.Web (Core with Startup.cs pattern)
    # ------------------------------------------------------------------
    p3_dir = os.path.join(target_dir, "LegacyStartup.Web")
    os.makedirs(p3_dir, exist_ok=True)
    oracle["projects"].append({
        "name": "LegacyStartup.Web",
        "style": "sdk",
        "target_framework": "net8.0",
        "path": "LegacyStartup.Web/LegacyStartup.Web.csproj"
    })

    w = LineCountingWriter()
    w.write_line('<Project Sdk="Microsoft.NET.Sdk.Web">')
    w.write_line('  <PropertyGroup>')
    w.write_line('    <TargetFramework>net8.0</TargetFramework>')
    w.write_line('  </PropertyGroup>')
    w.write_line('</Project>')
    with open(os.path.join(p3_dir, "LegacyStartup.Web.csproj"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))

    w = LineCountingWriter()
    w.write_line('namespace LegacyStartup.Web;')
    w.write_line('public class Startup')
    w.write_line('{')
    w.write_line('    public void ConfigureServices(IServiceCollection services)')
    w.write_line('    {')
    w.write_line('        services.AddControllers();')
    w.write_line('    }')
    w.write_line('    public void Configure(IApplicationBuilder app)')
    w.write_line('    {')
    l_s_m1 = w.write_line('        app.UseRouting();')
    l_s_m2 = w.write_line('        app.UseEndpoints(endpoints => endpoints.MapControllers());')
    w.write_line('    }')
    w.write_line('}')
    with open(os.path.join(p3_dir, "Startup.cs"), "wb") as f:
        f.write(w.get_content().encode("utf-8"))
    oracle["files"].append({"path": "LegacyStartup.Web/Startup.cs", "lines": len(w.lines)})
    oracle["pipeline_middlewares"].extend([
        {"middleware": "UseRouting", "order": 1, "line": l_s_m1, "file": "LegacyStartup.Web/Startup.cs"},
        {"middleware": "MapControllers", "order": 2, "line": l_s_m2, "file": "LegacyStartup.Web/Startup.cs"}
    ])

    # Sort all oracle arrays for determinism
    for k in oracle:
        if isinstance(oracle[k], list):
            oracle[k].sort(key=lambda x: json.dumps(x, sort_keys=True))

    oracle_path = os.path.join(target_dir, "expected-facts.json")
    with open(oracle_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(oracle, f, indent=2, sort_keys=True)

    secrets_path = os.path.join(target_dir, "planted-secrets.json")
    with open(secrets_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(oracle["planted_secrets"], f, indent=2, sort_keys=True)

    print(f"Generated golden-mvc-core with {len(oracle['projects'])} projects, {len(oracle['controllers'])} controllers, {len(oracle['actions'])} actions.")

if __name__ == "__main__":
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "tests", "fixtures", "golden-mvc-core")
    generate_golden_mvc_core(os.path.abspath(out_dir))
