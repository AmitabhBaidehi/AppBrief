namespace GoldenShop.Core.Entities
{
    public class Customer : BaseEntity
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public override bool Validate() => !string.IsNullOrEmpty(Email);
    }
}
