using System;
using System.Threading.Tasks;
using GoldenShop.Core.Entities;
namespace GoldenShop.Core.Services
{
    public class OrderService
    {
        public event EventHandler<Order> OrderPlaced;
        public async Task<bool> PlaceOrderAsync(Order order)
        {
            await Task.Yield();
            if (order.Validate())
            {
                OrderPlaced?.Invoke(this, order);
                return true;
            }
            return false;
        }
    }
}
