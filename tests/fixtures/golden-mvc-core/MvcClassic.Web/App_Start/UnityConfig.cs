using MvcClassic.Web.Services;
namespace MvcClassic.Web
{
    public class UnityConfig
    {
        public static void RegisterComponents()
        {
            container.RegisterType<IOrderService, OrderService>();
            container.RegisterType<ICustomerService, CustomerService>();
        }
    }
}
