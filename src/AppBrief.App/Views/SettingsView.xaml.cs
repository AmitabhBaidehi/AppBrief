using System.Windows;
using System.Windows.Controls;
using AppBrief.App.ViewModels;

namespace AppBrief.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();

    private void OnAiApiKeyChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox box && DataContext is SettingsPageViewModel settings)
        {
            settings.Inputs.ApiKeyInput = box.Password;
        }
    }

    private void OnProviderChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AiApiKeyBox is not null) AiApiKeyBox.Clear();
    }

    private async void OnTestConnection(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsPageViewModel settings) return;
        await settings.Inputs.TestProviderConnectionCommand.ExecuteAsync(null);
        if (settings.Inputs.ProviderConnectionSucceeded && settings.Inputs.KeyStatus == "Key saved") AiApiKeyBox.Clear();
    }
}
