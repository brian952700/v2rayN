namespace v2rayN.Converters;

// Supply line-break opportunities for WPF only. Tooltips, accessibility,
// exported links and the underlying address remain unchanged.
public sealed class EndpointDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is not string text || text.Length < 16) return value;
        var separator = text.LastIndexOf(':');
        if (separator < 1 || !ushort.TryParse(text.AsSpan(separator + 1), out _)) return text;
        var host = text[..separator];
        if (host.StartsWith('[') && host.EndsWith(']'))
            host = host.Replace(":", ":\u200B");
        else if (host.Contains('.'))
            host = host.Replace(".", ".\u200B");
        return host + "\u200B" + text[separator..];
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => System.Windows.Data.Binding.DoNothing;
}
