using System.IO;
using System.Net;
using System.Net.Http;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Security;
using AppBrief.Core.Providers;
using AppBrief.Extractors.Database.Connection;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class SettingsPageTests
{
    private static readonly string[] DiscoveredModels = { "model-one", "model-two" };

    [Test]
    public void ProviderProfiles_AddEditDisableRemoveAndPersistWithoutSecretValues()
    {
        using var harness = new TestHarness();
        var storeDirectory = Path.Combine(harness.Root, "user-settings");
        var profilesStore = new UserProviderProfilesStore(storeDirectory);
        using var viewModel = CreateViewModel(harness, profilesStore);
        viewModel.NewProfileName = "Test provider";
        viewModel.NewProfileKind = "openai-compatible";
        viewModel.NewProfileEndpoint = "https://provider.example/v1";
        viewModel.NewProfileModel = "model-a";
        viewModel.NewProfileEnvironmentVariable = "TEST_PROVIDER_KEY";
        viewModel.AddProviderProfileCommand.Execute(null);

        var profile = viewModel.ProviderProfiles.Single(p => p.DisplayName == "Test provider");
        Assert.That(File.Exists(Path.Combine(storeDirectory, "providers.user.json")), Is.True);
        var json = File.ReadAllText(Path.Combine(storeDirectory, "providers.user.json"));
        Assert.That(json, Does.Contain("TEST_PROVIDER_KEY"));
        Assert.That(json, Does.Not.Contain("CANARY-SECRET-123"));

        viewModel.SelectedSettingsProfile = profile;
        viewModel.NewProfileModel = "model-b";
        viewModel.AddProviderProfileCommand.Execute(null);
        profile = viewModel.ProviderProfiles.Single(p => p.DisplayName == "Test provider");
        Assert.That(profile.ModelId, Is.EqualTo("model-b"));

        viewModel.SelectedSettingsProfile = profile;
        viewModel.ToggleProviderProfileCommand.Execute(null);
        Assert.That(viewModel.ProviderProfiles.Single(p => p.Id == profile.Id).Enabled, Is.False);
        Assert.That(viewModel.SelectableProviderProfiles.Any(p => p.Id == profile.Id), Is.False);

        viewModel.SelectedSettingsProfile = viewModel.ProviderProfiles.Single(p => p.Id == profile.Id);
        viewModel.RemoveProviderProfileCommand.Execute(null);
        Assert.That(viewModel.ProviderProfiles.Any(p => p.Id == profile.Id), Is.False);
    }

    [Test]
    public void SettingsBanner_IsHonestAndBuiltInProfileCannotBeRemoved()
    {
        using var harness = new TestHarness();
        using var viewModel = CreateViewModel(harness, new UserProviderProfilesStore(Path.Combine(harness.Root, "settings")));
        Assert.That(viewModel.ProcessingBanner, Is.EqualTo("Everything stays on this computer."));
        viewModel.DataClassification = AppBrief.Contracts.Generation.DataClassification.Synthetic;
        viewModel.CloudConsentAccepted = true;
        Assert.That(viewModel.ProcessingBanner, Is.EqualTo("Cloud is on: only synthetic project data is sent to the providers you enabled."));
        var builtIn = viewModel.ProviderProfiles.Single(p => p.Id == "ollama");
        viewModel.SelectedSettingsProfile = builtIn;
        viewModel.RemoveProviderProfileCommand.Execute(null);
        Assert.That(viewModel.ProviderProfiles.Any(p => p.Id == "ollama"), Is.True);
        Assert.That(viewModel.AiSettingsMessage, Does.Contain("disabled, but not removed"));
    }

    [Test]
    public void ApiKey_SaveStatusAndSettingsFileNeverContainTheKey()
    {
        using var harness = new TestHarness();
        var directory = Path.Combine(harness.Root, "providers");
        var secrets = new InMemorySecretStore();
        using var viewModel = CreateViewModel(harness, new UserProviderProfilesStore(directory), secrets);
        viewModel.DataClassification = AppBrief.Contracts.Generation.DataClassification.Synthetic;
        viewModel.CloudConsentAccepted = true;
        viewModel.ProviderProfileId = viewModel.ProviderProfiles.First(p => p.IsCloud).Id;
        viewModel.ApiKeyInput = "CANARY-SECRET-123";
        viewModel.SaveApiKeyCommand.Execute(null);
        viewModel.SaveSettingsCommand.Execute(null);
        Assert.Multiple(() =>
        {
            Assert.That(viewModel.ApiKeyInput, Is.Empty);
            Assert.That(viewModel.KeyStatus, Is.EqualTo("Key saved"));
            Assert.That(secrets.TryGet($"ai/{viewModel.ProviderProfileId}", out var stored) && stored == "CANARY-SECRET-123", Is.True);
            Assert.That(File.ReadAllText(Path.Combine(directory, "providers.user.json")), Does.Not.Contain("CANARY-SECRET-123"));
        });
    }

    [Test]
    public async Task TestConnection_UsesSyntheticCloudGateAndListsModelsWithoutNetwork()
    {
        using var harness = new TestHarness();
        using var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"data\":[{\"id\":\"model-one\"},{\"id\":\"model-two\"}]}")
        };
        using var handler = new StubHandler(_ => response);
        using var client = new HttpClient(handler);
        var secrets = new InMemorySecretStore();
        using var viewModel = new InputsViewModel(harness.Workspace, harness.Picker, harness.Preferences, harness.Inventory,
            new SqlConnectionTester(), secureSecretStore: secrets,
            aiSettingsHttpClient: client, userProviderProfilesStore: new UserProviderProfilesStore(Path.Combine(harness.Root, "providers")));
        var cloud = viewModel.ProviderProfiles.First(p => p.IsCloud);
        viewModel.ProviderProfileId = cloud.Id;
        Assert.That(viewModel.CanShowConnectionTest, Is.True);
        Assert.That(viewModel.CanTestProvider, Is.False);
        await viewModel.TestProviderConnectionCommand.ExecuteAsync(null);
        Assert.That(handler.RequestCount, Is.EqualTo(0), "A blocked gate must not send a request.");
        viewModel.DataClassification = AppBrief.Contracts.Generation.DataClassification.Synthetic;
        viewModel.CloudConsentAccepted = true;
        viewModel.ProviderProfileId = cloud.Id;
        secrets.Save($"ai/{cloud.Id}", "unit-test-key");
        await viewModel.TestProviderConnectionCommand.ExecuteAsync(null);
        Assert.Multiple(() =>
        {
            Assert.That(viewModel.AiSettingsMessage, Is.EqualTo("Connected (2 models)"));
            Assert.That(viewModel.AvailableModels, Is.EqualTo(DiscoveredModels));
            Assert.That(viewModel.ProviderModelTag, Is.EqualTo("model-one"));
            Assert.That(handler.RequestCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task TestConnection_UsesEnteredKeyStoresItOnlyAfterSuccessAndShowsModelDetails()
    {
        using var harness = new TestHarness();
        using var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"data\":[{\"id\":\"model-one\",\"owned_by\":\"provider-team\",\"context_length\":128000}]}")
        };
        string? sentKey = null;
        using var handler = new StubHandler(request =>
        {
            sentKey = request.Headers.Authorization?.Parameter;
            return response;
        });
        using var client = new HttpClient(handler);
        var secrets = new InMemorySecretStore();
        var settingsDirectory = Path.Combine(harness.Root, "provider-settings");
        using var viewModel = new InputsViewModel(harness.Workspace, harness.Picker, harness.Preferences, harness.Inventory,
            new SqlConnectionTester(), secureSecretStore: secrets, aiSettingsHttpClient: client,
            userProviderProfilesStore: new UserProviderProfilesStore(settingsDirectory));
        var cloud = viewModel.ProviderProfiles.Single(profile => profile.Id == "gemini");
        viewModel.DataClassification = AppBrief.Contracts.Generation.DataClassification.Synthetic;
        viewModel.CloudConsentAccepted = true;
        viewModel.ProviderProfileId = cloud.Id;
        viewModel.ApiKeyInput = "temporary-test-key";

        await viewModel.TestProviderConnectionCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(sentKey, Is.EqualTo("temporary-test-key"));
            Assert.That(secrets.TryGet($"ai/{cloud.Id}", out var stored) && stored == "temporary-test-key", Is.True);
            Assert.That(viewModel.ApiKeyInput, Is.Empty);
            Assert.That(viewModel.ProviderConnectionSucceeded, Is.True);
            Assert.That(viewModel.AvailableModelOptions.Single().Display, Does.Contain("provider-team").And.Contain("128,000"));
            Assert.That(File.ReadAllText(Path.Combine(settingsDirectory, "providers.user.json")), Does.Not.Contain("temporary-test-key"));
        });
    }

    private static InputsViewModel CreateViewModel(TestHarness harness, UserProviderProfilesStore profilesStore, InMemorySecretStore? secrets = null) => new(
        harness.Workspace, harness.Picker, harness.Preferences, harness.Inventory,
        new SqlConnectionTester(), userProviderProfilesStore: profilesStore, secureSecretStore: secrets ?? new InMemorySecretStore());

    private sealed class InMemorySecretStore : ISecureSecretStore
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
        public void Save(string key, string secret) => _values[key] = secret;
        public bool TryGet(string key, out string? secret) => _values.TryGetValue(key, out secret);
        public void Remove(string key) => _values.Remove(key);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(respond(request));
        }
    }
}
