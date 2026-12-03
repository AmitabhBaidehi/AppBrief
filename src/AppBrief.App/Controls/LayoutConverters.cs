using System.Globalization;
using System.Windows.Data;

namespace AppBrief.App.Controls;

/// <summary>
/// Chooses one or two columns for the responsive card layout (UI-03).
/// </summary>
public sealed class WidthToColumnsConverter : IValueConverter
{
    /// <summary>Window width below which the responsive card grid stacks to one column.</summary>
    public const double StackBelow = 960d;

    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = culture;

        var threshold = parameter is string text
            && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : StackBelow;

        return value is double width && width >= threshold ? 2 : 1;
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
/// Reports whether a width reaches a threshold (default 768), used to switch table and card layouts.
/// </summary>
public sealed class WidthAtLeastConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = culture;

        var threshold = parameter is string text
            && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : 768d;

        return value is double width && width >= threshold;
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = parameter;
        _ = culture;
        throw new NotSupportedException("WidthAtLeastConverter is one way.");
    }
}

/// <summary>
/// Chooses four, two or one KPI columns for the metric strip.
/// </summary>
public sealed class WidthToKpiColumnsConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = parameter;
        _ = culture;

        return value is double width ? width >= 1280d ? 4 : width >= 768d ? 2 : 1 : 4;
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = parameter;
        _ = culture;
        throw new NotSupportedException("WidthToKpiColumnsConverter is one way.");
    }
}

/// <summary>
/// Shows the wide layout at 768 px and above, and the compact layout below it.
/// </summary>
public sealed class WidthToLayoutVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = culture;

        var compact = parameter is string text && string.Equals(text, "compact", StringComparison.OrdinalIgnoreCase);
        var isWide = value is double width && width >= 768d;
        return isWide != compact
            ? System.Windows.Visibility.Visible
            : System.Windows.Visibility.Collapsed;
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        _ = targetType;
        _ = parameter;
        _ = culture;
        throw new NotSupportedException("WidthToLayoutVisibilityConverter is one way.");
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
