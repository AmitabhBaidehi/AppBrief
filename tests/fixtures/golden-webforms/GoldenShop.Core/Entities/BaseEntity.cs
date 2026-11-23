using System;
using GoldenShop.Common.Interfaces;
namespace GoldenShop.Core.Entities
{
    public abstract class BaseEntity : IAuditable
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public abstract bool Validate();
    }
}
