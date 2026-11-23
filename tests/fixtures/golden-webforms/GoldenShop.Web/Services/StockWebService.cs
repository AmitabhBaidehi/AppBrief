using System.Web.Services;
namespace GoldenShop.Web.Services
{
    [WebService(Namespace = "http://tempuri.org/")]
    public class StockWebService : WebService
    {
        [WebMethod]
        public int GetStock(int productId) => 100;
    }
}
