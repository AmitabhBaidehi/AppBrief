namespace GoldenShop.Core.Configuration
{
    public class PaymentConfig
    {
        public string SecretToken { get; set; } = "FAKE_CORE_PAYMENT_CONFIG_TOKEN_456";
        public string ServiceUrl { get; set; } = "https://payments.internal";
    }
}
