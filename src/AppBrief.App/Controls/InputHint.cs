using System.Windows;
using System.Windows.Controls;

namespace AppBrief.App.Controls;

/// <summary>
/// Attached hint text shown inside empty input controls (placeholder support).
/// </summary>
public static class InputHint
{
    /// <summary>
    /// Hint text shown while the control is empty.
    /// </summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
        "Text",
        typeof(string),
        typeof(InputHint),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>
    /// Reads the hint text.
    /// </summary>
    /// <param name="element">Target element.</param>
    /// <returns>The hint text.</returns>
    public static string GetText(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(TextProperty);
    }

    /// <summary>
    /// Sets the hint text.
    /// </summary>
    /// <param name="element">Target element.</param>
    /// <param name="value">Hint text.</param>
    public static void SetText(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextProperty, value);
    }

    /// <summary>
    /// True when the control renders a hint because its value is empty.
    /// </summary>
    public static readonly DependencyProperty ShowHintProperty = DependencyProperty.RegisterAttached(
        "ShowHint",
        typeof(bool),
        typeof(InputHint),
        new PropertyMetadata(true));

    /// <summary>
    /// Reads whether the hint should be shown.
    /// </summary>
    /// <param name="element">Target element.</param>
    /// <returns>True when hints are shown.</returns>
    public static bool GetShowHint(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(ShowHintProperty);
    }

    /// <summary>
    /// Sets whether the hint should be shown.
    /// </summary>
    /// <param name="element">Target element.</param>
    /// <param name="value">True to show the hint.</param>
    public static void SetShowHint(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ShowHintProperty, value);
    }

    /// <summary>
    /// Gets the hint of a text box, when it is a text box.
    /// </summary>
    /// <param name="control">Control to inspect.</param>
    /// <returns>The hint text or an empty string.</returns>
    public static string HintOf(Control? control)
    {
        return control is null ? string.Empty : GetText(control);
    }
}
