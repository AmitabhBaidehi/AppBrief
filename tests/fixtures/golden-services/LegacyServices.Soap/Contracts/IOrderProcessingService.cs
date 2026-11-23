using System;
using System.Runtime.Serialization;
using System.ServiceModel;

namespace LegacyServices.Soap.Contracts
{
    [ServiceContract(Namespace = "http://tempuri.org/services/orders")]
    public interface IOrderProcessingService
    {
        [OperationContract]
        OrderResult SubmitOrder(OrderSubmission submission);

        [OperationContract]
        OrderStatus CheckStatus(string orderNumber);

        [OperationContract(IsOneWay = true)]
        void CancelOrder(string orderNumber);
    }

    [DataContract]
    public class OrderSubmission
    {
        [DataMember]
        public string OrderNumber { get; set; }
        [DataMember]
        public decimal TotalAmount { get; set; }
    }

    [DataContract]
    public class OrderResult
    {
        [DataMember]
        public bool Success { get; set; }
        [DataMember]
        public string ConfirmationId { get; set; }
    }

    public enum OrderStatus
    {
        Pending,
        Processing,
        Shipped,
        Cancelled
    }
}
