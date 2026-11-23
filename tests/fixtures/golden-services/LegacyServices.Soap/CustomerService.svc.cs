using System;
using LegacyServices.Soap.Contracts;

namespace LegacyServices.Soap
{
    public class CustomerService : ICustomerService
    {
        public CustomerDto GetCustomer(int id) => new CustomerDto { Id = id, Name = "Acme Corp" };
        public void SaveCustomer(CustomerDto customer) { }
        public void NotifyCustomerUpdated(int id) { }
    }
}
