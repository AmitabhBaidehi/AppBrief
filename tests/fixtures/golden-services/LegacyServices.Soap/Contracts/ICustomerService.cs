using System;
using System.Runtime.Serialization;
using System.ServiceModel;

namespace LegacyServices.Soap.Contracts
{
    [ServiceContract(Namespace = "http://tempuri.org/services/customer", Name = "ICustomerService")]
    public interface ICustomerService
    {
        [OperationContract]
        [FaultContract(typeof(ServiceFaultDetail))]
        CustomerDto GetCustomer(int id);

        [OperationContract]
        void SaveCustomer(CustomerDto customer);

        [OperationContract(IsOneWay = true)]
        void NotifyCustomerUpdated(int id);
    }

    [DataContract(Namespace = "http://tempuri.org/services/customer/models")]
    public class CustomerDto
    {
        [DataMember]
        public int Id { get; set; }

        [DataMember(IsRequired = true)]
        public string Name { get; set; }

        [DataMember]
        public string Email { get; set; }
    }

    [DataContract]
    public class ServiceFaultDetail
    {
        [DataMember]
        public string ErrorCode { get; set; }

        [DataMember]
        public string Message { get; set; }
    }
}
