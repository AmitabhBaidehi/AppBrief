using System.IO;
using AppBrief.App.ViewModels;
using AppBrief.Core.Providers;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class AiSettingsTests
{
    [Test]
    public void Settings_BlockCloudUntilConsentAndSyntheticClassification_AndPersistSafeStatus()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.ProjectName = "Consent project";
        viewModel.WorkspaceFolder = Path.Combine(harness.Root, "consent-project");
        viewModel.CreateProject();
        var cloud = new ProviderProfile("cloud-test", "openai-compatible", new Uri("https://provider.invalid/v1"), "model-x", "APPBRIEF_TEST_KEY", true, "synthetic test");
        viewModel.ProviderProfiles.Add(cloud);

        viewModel.ProcessingMode = AppBrief.Contracts.Generation.ProcessingMode.CloudAllowed;
        Assert.That(viewModel.ProcessingMode, Is.EqualTo(AppBrief.Contracts.Generation.ProcessingMode.LocalOnly));
        viewModel.SelectProviderProfile(cloud);
        Assert.That(viewModel.ProviderProfileId, Is.EqualTo("ollama"));
        Assert.That(viewModel.CloudGateReason, Does.Contain("Cloud allowed mode"));

        viewModel.DataClassification = AppBrief.Contracts.Generation.DataClassification.Synthetic;
        viewModel.SelectProviderProfile(cloud);
        Assert.That(viewModel.ProviderProfileId, Is.EqualTo("ollama"));
        Assert.That(viewModel.CloudGateReason, Does.Contain("Cloud allowed mode"));

        viewModel.CloudConsentAccepted = true;
        viewModel.SelectProviderProfile(cloud);
        Assert.Multiple(() =>
        {
            Assert.That(viewModel.ProcessingModeBadge, Is.EqualTo("Cloud allowed"));
            Assert.That(viewModel.ProviderBadge, Is.EqualTo("cloud-test · model-x"));
            Assert.That(viewModel.ReplayBadge, Is.EqualTo("Live"));
            Assert.That(viewModel.KeyStatus, Is.AnyOf("Key found (environment)", "Key not found"));
            Assert.That(viewModel.SelectableProviderProfiles, Does.Contain(cloud));
        });

        using var persisted = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(viewModel.WorkspaceFolder, "appbrief.json")));
        Assert.Multiple(() =>
        {
            Assert.That(persisted.RootElement.GetProperty("processingPolicy").GetProperty("mode").GetInt32(), Is.EqualTo(1));
            Assert.That(persisted.RootElement.GetProperty("processingPolicy").GetProperty("classification").GetInt32(), Is.EqualTo(1));
            Assert.That(persisted.RootElement.GetProperty("processingPolicy").GetProperty("cloudConsentRecordedAtUtc").GetDateTimeOffset(), Is.Not.EqualTo(default(DateTimeOffset)));
            Assert.That(persisted.RootElement.GetProperty("providerProfileId").GetString(), Is.EqualTo("cloud-test"));
        });
    }
}
