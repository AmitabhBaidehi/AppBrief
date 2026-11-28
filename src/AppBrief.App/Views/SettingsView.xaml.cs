using System.Windows;
using System.Windows.Controls;
using AppBrief.App.ViewModels;

namespace AppBrief.App.Views;

public partial class SettingsView : UserControl
{
    private bool _syncingKey;

    public SettingsView() => InitializeComponent();

    private void OnAiApiKeyChanged(object sender, RoutedEventArgs e)
    {
        if (_syncingKey) return;
        if (sender is PasswordBox box && DataContext is SettingsPageViewModel settings)
        {
            _syncingKey = true;
            AiApiKeyTextBox.Text = box.Password;
            settings.Inputs.ApiKeyInput = box.Password;
            _syncingKey = false;
        }
    }

    private void OnAiApiKeyTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingKey) return;
        if (sender is TextBox box && DataContext is SettingsPageViewModel settings)
        {
            _syncingKey = true;
            AiApiKeyBox.Password = box.Text;
            settings.Inputs.ApiKeyInput = box.Text;
            _syncingKey = false;
        }
    }

    private void OnShowKeyChecked(object sender, RoutedEventArgs e)
    {
        AiApiKeyTextBox.Text = AiApiKeyBox.Password;
        AiApiKeyBox.Visibility = Visibility.Collapsed;
        AiApiKeyTextBox.Visibility = Visibility.Visible;
        ShowKeyToggle.Content = "Hide";
    }

    private void OnShowKeyUnchecked(object sender, RoutedEventArgs e)
    {
        AiApiKeyBox.Password = AiApiKeyTextBox.Text;
        AiApiKeyTextBox.Visibility = Visibility.Collapsed;
        AiApiKeyBox.Visibility = Visibility.Visible;
        ShowKeyToggle.Content = "Show";
    }

    private void OnProviderChanged(object sender, SelectionChangedEventArgs e)
    {
        _syncingKey = true;
        if (AiApiKeyBox is not null) AiApiKeyBox.Clear();
        if (AiApiKeyTextBox is not null) AiApiKeyTextBox.Clear();
        _syncingKey = false;
    }

    private async void OnTestConnection(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsPageViewModel settings) return;
        await settings.Inputs.TestProviderConnectionCommand.ExecuteAsync(null);
        if (settings.Inputs.ProviderConnectionSucceeded && settings.Inputs.KeyStatus == "Key saved")
        {
            _syncingKey = true;
            AiApiKeyBox.Clear();
            AiApiKeyTextBox.Clear();
            _syncingKey = false;
        }
    }
}
