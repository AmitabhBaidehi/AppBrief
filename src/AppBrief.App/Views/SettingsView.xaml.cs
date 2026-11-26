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
            if (settings.Inputs.ApiKeyInput.Length == 0 && box.Password.Length > 0) { box.Clear(); return; }
            settings.Inputs.ApiKeyInput = box.Password;
        }
    }

    private void OnSaveAiApiKey(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsPageViewModel settings) return;
        settings.Inputs.SaveApiKeyCommand.Execute(null);
        if (string.IsNullOrEmpty(settings.Inputs.ApiKeyInput)) AiApiKeyBox.Clear();
    }
}
