namespace MvcClassic.Web.Services
{
    public interface IOrderService { void Process(); }
    public class OrderService : IOrderService { public void Process() { } }
    public interface ICustomerService { void Get(); }
    public class CustomerService : ICustomerService { public void Get() { } }
}
