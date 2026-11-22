using AppBrief.Core.Security;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Security;

[TestFixture]
public class SecretMaskerGeneralTests
{
    [Test]
    public void Mask_RealisticSecrets_MustBeMasked()
    {
        var secrets = new[]
        {
            // 1. Connection string with password
            "Server=db.prod.company.com;Database=FinCore;User Id=app_service;Password=VeryStr0ngP@ssw0rd99!;",
            // 2. JSON API Key
            "{\"apiKey\": \"sk_live_99887766554433221100aabbcc\"}",
            // 3. JSON Bearer Token
            "{\"access_token\": \"eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.e30.t-IDcSemACt8x4iTMC6Y5uZ3iHg7yEy4MQGsM3r_JYw\"}",
            // 4. HTTP Authorization Bearer Header
            "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.token1234567890",
            // 5. Config key-value secret
            "client_secret = 9f8e7d6c5b4a3928170e_super_secret_value",
            // 6. SQL default / variable assignment with salt/token
            "DECLARE @Salt VARCHAR(32) = 'salt_value_8877665544332211';",
            // 7. Extended property or comment with secret value
            "Primary webhook gateway. Production Secret: sec_key_778899aabbccddeeff0011",
            // 8. PEM private key
            "-----BEGIN RSA PRIVATE KEY-----\nMIIEowIBAAKCAQEA0Y1m9...test\n-----END RSA PRIVATE KEY-----"
        };

        foreach (var sec in secrets)
        {
            var masked = SecretMasker.Mask(sec);
            Assert.That(masked, Does.Contain("***MASKED***"), $"Must mask secret in: {sec}");
            Assert.That(masked, Does.Not.Contain("VeryStr0ngP@ssw0rd99!"));
            Assert.That(masked, Does.Not.Contain("sk_live_99887766554433221100aabbcc"));
            Assert.That(masked, Does.Not.Contain("t-IDcSemACt8x4iTMC6Y5uZ3iHg7yEy4MQGsM3r_JYw"));
            Assert.That(masked, Does.Not.Contain("token1234567890"));
            Assert.That(masked, Does.Not.Contain("9f8e7d6c5b4a3928170e_super_secret_value"));
            Assert.That(masked, Does.Not.Contain("salt_value_8877665544332211"));
            Assert.That(masked, Does.Not.Contain("sec_key_778899aabbccddeeff0011"));
            Assert.That(masked, Does.Not.Contain("MIIEowIBAAKCAQEA0Y1m9"));
        }
    }

    [Test]
    public void Mask_OrdinaryStrings_MustNotBeMasked()
    {
        var nonSecrets = new[]
        {
            // 1. Normal table name
            "sales.CustomerOrdersArchive",
            // 2. GUID in query or diagnostic
            "Task failed with correlation id 4a9d7b82-1234-4a5b-8c9d-abcdef012345",
            // 3. Normal sentence in documentation or comment
            "This stored procedure recalculates order totals after discount.",
            // 4. SQL identifier containing 'token' or 'password' as part of PascalCase column/table
            "SELECT PasswordResetToken, TokenExpirationDate FROM identity.UserAccounts",
            // 5. SHA-256 hash in comment or audit log
            "File checksum calculated: e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
            // 6. Column name with secret keyword prefix
            "ALTER TABLE billing.Invoices ADD SecretQuestionId INT NOT NULL;",
            // 7. Error message with SQL code
            "Execution failed with SQL error 229: SELECT permission was denied on object 'Orders'.",
            // 8. Standard connection string without password (Windows auth)
            "Server=tcp:sqlserver.internal.net,1433;Database=Sales;Integrated Security=SSPI;TrustServerCertificate=True;"
        };

        foreach (var text in nonSecrets)
        {
            var masked = SecretMasker.Mask(text);
            Assert.That(masked, Is.EqualTo(text), $"Ordinary text must NOT be masked: {text}");
        }
    }
}
