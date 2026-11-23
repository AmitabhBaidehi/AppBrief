using System.Globalization;
using System.Windows.Data;

namespace AppBrief.App.Controls;

/// <summary>
/// Chooses one or two columns for the responsive card layout (UI-03).
/// </summary>
public sealed class WidthToColumnsConverter : IValueConverter
{
    /// <summary>Window width below which cards stack vertically.</summary>
    public const double StackBelow = 1100d;

    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = parameter;
        _ = culture;

        return value is double width && width >= StackBelow ? 2 : 1;
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = parameter;
        _ = culture;
        throw new NotSupportedException("WidthToColumnsConverter is one way.");
    }
}

/// <summary>
/// Shows an element when the bound flag is false.
/// </summary>
public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = parameter;
        _ = culture;

        return value is true ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = parameter;
        _ = culture;
        throw new NotSupportedException("InverseBooleanToVisibilityConverter is one way.");
    }
}
