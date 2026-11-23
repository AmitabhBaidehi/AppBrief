using System;
using LegacyServices.Soap.Contracts;

namespace LegacyServices.Soap
{
    public class OrderProcessingService : IOrderProcessingService
    {
        public OrderResult SubmitOrder(OrderSubmission submission) => new OrderResult { Success = true, ConfirmationId = "CONF-101" };
        public OrderStatus CheckStatus(string orderNumber) => OrderStatus.Processing;
        public void CancelOrder(string orderNumber) { }
    }
}
