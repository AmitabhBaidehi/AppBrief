namespace GoldenShop.Core.Entities
{
    public sealed class PremiumCustomer : Customer
    {
        public decimal DiscountPercent { get; set; }
        public decimal CalculateDiscount(decimal total) => total * (DiscountPercent / 100m);
    }
}
