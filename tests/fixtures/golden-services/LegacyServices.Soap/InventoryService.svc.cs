using System;
using LegacyServices.Soap.Contracts;

namespace LegacyServices.Soap
{
    public class InventoryService : IInventoryService
    {
        public int CheckStock(string sku) => 42;
        public void ReserveStock(string sku, int count) { }
    }
}
