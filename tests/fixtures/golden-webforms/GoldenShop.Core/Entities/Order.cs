using System.Collections.Generic;
using GoldenShop.Common.Models;
namespace GoldenShop.Core.Entities
{
    public class Order : BaseEntity
    {
        public int CustomerId { get; set; }
        public OrderStatus Status { get; set; }
        public List<OrderItem> Items { get; set; } = new List<OrderItem>();
        public override bool Validate() => CustomerId > 0 && Items != null && Items.Count > 0;
    }
}
