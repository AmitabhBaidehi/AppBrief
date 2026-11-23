using GoldenShop.Common.Models;
namespace GoldenShop.Core.Entities
{
    public class Product : BaseEntity
    {
        public string Title { get; set; }
        public Money Price { get; set; }
        public int StockQuantity { get; set; }
        public override bool Validate() => !string.IsNullOrEmpty(Title) && StockQuantity >= 0;
    }
}
