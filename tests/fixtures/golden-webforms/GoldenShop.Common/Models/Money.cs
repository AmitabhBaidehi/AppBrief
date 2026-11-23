using System;
namespace GoldenShop.Common.Models
{
    [Serializable]
    public struct Money : IEquatable<Money>
    {
        public decimal Amount { get; }
        public string Currency { get; }
        public Money(decimal amount, string currency)
        {
            Amount = amount;
            Currency = currency ?? "USD";
        }
        public bool Equals(Money other) => Amount == other.Amount && Currency == other.Currency;
    }
}
