using AppBrief.Extractors.Code.Parsing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Security;

[TestFixture]
public sealed class ConfigSecretIngestionTests
{
    [Test]
    public async Task ParseConfigFile_MasksApiKeyLikeAppSettingAtIngestion()
    {
        var path = Path.Combine(Path.GetTempPath(), "AppBrief-secret-" + Guid.NewGuid().ToString("N") + ".config");
        try
        {
            await File.WriteAllTextAsync(path,
                "<configuration><appSettings><add key=\"billingGatewayCredential\" value=\"CANARY-SECRET-123\" /></appSettings><connectionStrings><add name=\"Primary\" connectionString=\"Server=localhost;Database=Synthetic;User Id=app;Password=CANARY-SECRET-123;\" /></connectionStrings></configuration>");

            var entries = await ConfigFileParser.ParseConfigFileAsync(path, "web.config", "Synthetic");
            Assert.That(entries, Has.Count.EqualTo(2));
            Assert.That(entries.Select(entry => entry.Value), Has.None.Contains("CANARY-SECRET-123"));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
