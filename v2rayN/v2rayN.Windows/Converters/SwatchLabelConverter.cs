using System.Globalization;
using System.Windows.Data;

namespace v2rayN.Converters;

public sealed class SwatchLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var name = value as string ?? string.Empty;
        return ResUI.ResourceManager.GetString("Swatch_" + name, ResUI.Culture) ?? name.UpperFirstChar();
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
