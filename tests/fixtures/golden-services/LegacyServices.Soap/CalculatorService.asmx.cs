using System;
using System.Web.Services;

namespace LegacyServices.Soap
{
    [WebService(Namespace = "http://tempuri.org/services/calculator")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    public class CalculatorService : WebService
    {
        [WebMethod(Description = "Performs addition")]
        public int Add(int a, int b)
        {
            return a + b;
        }

        [WebMethod(Description = "Performs subtraction")]
        public int Subtract(int a, int b)
        {
            return a - b;
        }

        [WebMethod(Description = "Computes complex calculation request")]
        public CalculationResult ComputeComplex(CalculationRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return new CalculationResult { Value = request.OperandA * request.OperandB, Status = "Success" };
        }

        [WebMethod]
        public void ResetState()
        {
        }

        [WebMethod(MessageName = "AddWithPrecision")]
        public double Add(double a, double b)
        {
            return a + b;
        }

        [WebMethod]
        public CalculationHistory GetHistory(int limit)
        {
            return new CalculationHistory { Count = limit };
        }
    }

    public class CalculationRequest
    {
        public double OperandA { get; set; }
        public double OperandB { get; set; }
        public string Operation { get; set; }
    }

    public class CalculationResult
    {
        public double Value { get; set; }
        public string Status { get; set; }
    }

    public class CalculationHistory
    {
        public int Count { get; set; }
    }
}
