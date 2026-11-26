namespace AppBrief.App.ViewModels;

/// <summary>Settings screen wrapper for the shared project AI settings.</summary>
public sealed class SettingsPageViewModel(InputsViewModel inputs)
{
    public InputsViewModel Inputs { get; } = inputs ?? throw new ArgumentNullException(nameof(inputs));
}
