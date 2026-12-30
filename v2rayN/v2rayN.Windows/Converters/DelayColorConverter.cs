using System.Windows.Media;

namespace v2rayN.Converters;

public class DelayColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (parameter is "Display") return value?.ToString() == "-1" ? ShellText.Failed : value;
        var delay = value?.ToString().ToInt() ?? 0;
        if (parameter is "Band") return delay switch { < 0 => "Error", 0 => "Pending", <= 500 => "Good", _ => "Slow" };

        return delay switch
        {
            <= 0 => new SolidColorBrush(Colors.Red),
            <= 500 => new SolidColorBrush(Colors.Green),
            _ => new SolidColorBrush(Colors.IndianRed)
        };
    }

    public object? ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        return null;
    }
}
