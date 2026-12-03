using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AppBrief.App.ViewModels;

namespace AppBrief.App.Views;

public partial class SettingsView : UserControl
{
    private readonly DispatcherTimer _toastTimer;
    private bool _syncingKey;

    public SettingsView()
    {
        InitializeComponent();
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _toastTimer.Tick += OnToastTick;
        Loaded += (_, _) =>
        {
            UpdatePrivacyLayout();
            SyncApiKeyBoxesFromViewModel();
            if (DataContext is SettingsPageViewModel settings &&
                settings.Inputs.CanTestProvider &&
                (!settings.Inputs.IsCloudProfile || settings.Inputs.KeyStatus != "Key not found"))
            {
                settings.Inputs.LoadProviderModels();
            }
        };
    }

    private void SyncApiKeyBoxesFromViewModel()
    {
        if (DataContext is not SettingsPageViewModel settings)
        {
            return;
        }

        _syncingKey = true;
        var key = !string.IsNullOrEmpty(settings.Inputs.ApiKeyInput)
            ? settings.Inputs.ApiKeyInput
            : settings.Inputs.TryGetSavedApiKey(out var savedKey)
                ? savedKey
                : string.Empty;
        if (AiApiKeyBox.Password != key)
        {
            AiApiKeyBox.Password = key;
        }

        if (AiApiKeyTextBox.Text != key)
        {
            AiApiKeyTextBox.Text = key;
        }

        _syncingKey = false;
    }

    private void OnPageSizeChanged(object sender, SizeChangedEventArgs e) => UpdatePrivacyLayout();

    private void OnToastTick(object? sender, EventArgs e)
    {
        _toastTimer.Stop();
        if (DataContext is SettingsPageViewModel settings)
        {
            settings.IsToastVisible = false;
        }
    }

    private void ShowToastForThreeSeconds()
    {
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void UpdatePrivacyLayout()
    {
        if (PrivacySecond is null)
        {
            return;
        }

        if (ActualWidth > 0 && ActualWidth < 768)
        {
            PrivacySecondColumn.Width = new GridLength(0);
            Grid.SetRow(PrivacySecond, 1);
            Grid.SetColumn(PrivacySecond, 0);
            Grid.SetColumnSpan(PrivacySecond, 2);
            PrivacySecond.Margin = new Thickness(0, 12, 0, 0);
        }
        else
        {
            PrivacySecondColumn.Width = new GridLength(1, GridUnitType.Star);
            Grid.SetRow(PrivacySecond, 0);
            Grid.SetColumn(PrivacySecond, 2);
            Grid.SetColumnSpan(PrivacySecond, 1);
            PrivacySecond.Margin = new Thickness(0);
        }
    }

    private void OnSettingChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsPageViewModel settings)
        {
            settings.MarkDirty();
        }
    }

    private void OnAiApiKeyChanged(object sender, RoutedEventArgs e)
    {
        if (_syncingKey)
        {
            return;
        }

        if (sender is PasswordBox box && DataContext is SettingsPageViewModel settings)
        {
            _syncingKey = true;
            AiApiKeyTextBox.Text = box.Password;
            settings.Inputs.ApiKeyInput = box.Password;
            settings.MarkDirty();
            _syncingKey = false;
        }
    }

    private void OnAiApiKeyTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingKey)
        {
            return;
        }

        if (sender is TextBox box && DataContext is SettingsPageViewModel settings)
        {
            _syncingKey = true;
            AiApiKeyBox.Password = box.Text;
            settings.Inputs.ApiKeyInput = box.Text;
            settings.MarkDirty();
            _syncingKey = false;
        }
    }

    private void OnShowKeyChecked(object sender, RoutedEventArgs e)
    {
        AiApiKeyTextBox.Text = AiApiKeyBox.Password;
        AiApiKeyBox.Visibility = Visibility.Collapsed;
        AiApiKeyTextBox.Visibility = Visibility.Visible;
    }

    private void OnShowKeyUnchecked(object sender, RoutedEventArgs e)
    {
        AiApiKeyBox.Password = AiApiKeyTextBox.Text;
        AiApiKeyTextBox.Visibility = Visibility.Collapsed;
        AiApiKeyBox.Visibility = Visibility.Visible;
    }

    private void OnPasteKey(object sender, RoutedEventArgs e)
    {
        if (!Clipboard.ContainsText())
        {
            return;
        }

        var key = Clipboard.GetText().Trim();
        if (key.Length == 0)
        {
            return;
        }

        _syncingKey = true;
        AiApiKeyBox.Password = key;
        AiApiKeyTextBox.Text = key;
        _syncingKey = false;
        if (DataContext is SettingsPageViewModel settings)
        {
            settings.Inputs.ApiKeyInput = key;
            settings.MarkDirty();
        }
    }

    private void OnProviderChanged(object sender, SelectionChangedEventArgs e)
    {
        SyncApiKeyBoxesFromViewModel();
        if (DataContext is SettingsPageViewModel settings)
        {
            settings.MarkDirty();
        }
    }

    private void OnModelComboClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is ComboBox combo && !combo.IsDropDownOpen)
        {
            combo.IsDropDownOpen = true;
        }
    }

    private async void OnTestConnection(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsPageViewModel settings)
        {
            return;
        }

        await settings.TestConnectionAsync();
    }

    private void OnSaveSettings(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsPageViewModel settings)
        {
            return;
        }

        settings.SaveCommand.Execute(null);
        ShowToastForThreeSeconds();
    }

    private void OnResetSettings(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsPageViewModel settings)
        {
            return;
        }

        settings.ResetToDefaultsCommand.Execute(null);
        _syncingKey = true;
        AiApiKeyBox.Clear();
        AiApiKeyTextBox.Clear();
        _syncingKey = false;
        ShowToastForThreeSeconds();
    }
}
