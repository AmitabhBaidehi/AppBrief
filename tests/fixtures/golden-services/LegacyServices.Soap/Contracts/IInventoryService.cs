using System;
using System.ServiceModel;

namespace LegacyServices.Soap.Contracts
{
    [ServiceContract]
    public interface IInventoryService
    {
        [OperationContract]
        int CheckStock(string sku);

        [OperationContract]
        void ReserveStock(string sku, int count);
    }
}
