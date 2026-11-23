using System.Collections.ObjectModel;
using AppBrief.Contracts.Configuration;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// The four screens of the flow (FR-UI-01).
/// </summary>
public enum AppScreen
{
    Inputs,
    AnalysisPlan,
    LiveRun,
    Documents
}

/// <summary>
/// A sidebar entry. Unavailable screens carry a plain-English reason (UI-05).
/// </summary>
public sealed class NavigationItem
{
    /// <summary>
    /// Initializes a navigation item.
    /// </summary>
    /// <param name="screen">Target screen.</param>
    /// <param name="title">Sidebar label.</param>
    /// <param name="reason">Why the screen is unavailable, or null when it is available.</param>
    public NavigationItem(AppScreen screen, string title, string? reason = null)
    {
        Screen = screen;
        Title = title;
        Reason = reason;
    }

    /// <summary>Gets the target screen.</summary>
    public AppScreen Screen { get; }

    /// <summary>Gets the sidebar label.</summary>
    public string Title { get; }

    /// <summary>Gets the reason the screen is unavailable, or null.</summary>
    public string? Reason { get; }

    /// <summary>Gets a value indicating whether the screen can be opened.</summary>
    public bool IsEnabled => Reason is null;

    /// <summary>Gets the accessibility name combining label and state.</summary>
    public string AccessibleName => IsEnabled ? Title : $"{Title}. Unavailable: {Reason}";
}

/// <summary>
/// Root shell view model: central branding, sidebar navigation and screen hosting (FR-UI-01, UI-05).
/// </summary>
public sealed partial class MainShellViewModel : ObservableObject
{
    [ObservableProperty]
    private object? _currentContent;

    [ObservableProperty]
    private string _screenTitle = string.Empty;

    [ObservableProperty]
    private string _screenSubtitle = string.Empty;

    [ObservableProperty]
    private NavigationItem? _selectedItem;

    /// <summary>
    /// Initializes the shell.
    /// </summary>
    /// <param name="identity">Central product identity (the only source of brand strings).</param>
    /// <param name="inputs">Inputs screen view model.</param>
    /// <param name="analysisPlan">Analysis plan screen view model.</param>
    public MainShellViewModel(IProductIdentity identity, InputsViewModel inputs, AnalysisPlanViewModel analysisPlan)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(analysisPlan);

        Inputs = inputs;
        AnalysisPlan = analysisPlan;

        ProductName = identity.Name;
        Tagline = identity.Tagline;
        WindowTitle = identity.Name;

        NavItems = new ObservableCollection<NavigationItem>
        {
            new(AppScreen.Inputs, "Inputs"),
            new(AppScreen.AnalysisPlan, "Analysis plan"),
            new(AppScreen.LiveRun, "Live run", "Available after you start a run"),
            new(AppScreen.Documents, "Documents", "Available after the first run; the document viewer arrives in the next milestone")
        };

        SelectedItem = NavItems[0];
    }

    /// <summary>Gets the product name from the central identity.</summary>
    public string ProductName { get; }

    /// <summary>Gets the product tagline from the central identity.</summary>
    public string Tagline { get; }

    /// <summary>Gets the window title.</summary>
    public string WindowTitle { get; }

    /// <summary>Gets the Inputs screen view model.</summary>
    public InputsViewModel Inputs { get; }

    /// <summary>Gets the Analysis plan screen view model.</summary>
    public AnalysisPlanViewModel AnalysisPlan { get; }

    /// <summary>Gets the sidebar entries.</summary>
    public ObservableCollection<NavigationItem> NavItems { get; }

    /// <summary>
    /// Navigates to a screen when it is available.
    /// </summary>
    /// <param name="item">Sidebar entry chosen by the user.</param>
    [RelayCommand]
    public void Navigate(NavigationItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedItem = item;
    }

    partial void OnSelectedItemChanged(NavigationItem? value)
    {
        if (value is null || !value.IsEnabled)
        {
            return;
        }

        switch (value.Screen)
        {
            case AppScreen.Inputs:
                ScreenTitle = "Inputs";
                ScreenSubtitle = "Tell the analysis where the code and database live. Nothing is written to either one.";
                CurrentContent = Inputs;
                break;
            case AppScreen.AnalysisPlan:
                AnalysisPlan.Refresh();
                ScreenTitle = "Analysis plan";
                ScreenSubtitle = "What the run will do, based on the inputs that are valid right now.";
                CurrentContent = AnalysisPlan;
                break;
            default:
                break;
        }
    }
}
