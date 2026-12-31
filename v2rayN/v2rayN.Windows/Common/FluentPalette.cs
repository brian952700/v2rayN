using System.Windows.Media;

namespace v2rayN.Common;

// Application resources are replaced together when the WPF material theme changes.
internal static class FluentPalette
{
    private static bool _dark;
    private static Color _primary;
    private static bool _watching;
    public static void Apply(Color background, Color primary)
    {
        _dark = background.R * 299 + background.G * 587 + background.B * 114 < 128000;
        _primary = primary;
        if (!_watching)
        {
            _watching = true;
            SystemParameters.StaticPropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SystemParameters.HighContrast))
                    Application.Current?.Dispatcher.InvokeAsync(Refresh);
            };
        }
        Refresh();
    }

    private static void Refresh()
    {
        var app = Application.Current;
        if (app == null) return;
        var hc = SystemParameters.HighContrast;
        void Set(string key, string light, string dark, Color system)
        {
            var brush = new SolidColorBrush(hc ? system : (Color)ColorConverter.ConvertFromString(_dark ? dark : light));
            brush.Freeze();
            app.Resources[key] = brush;
        }
        var fill = SystemColors.WindowColor;
        var ink = SystemColors.WindowTextColor;
        Set("Shell", "#EDF0F5", "#131824", fill);
        Set("CanvasFill", "#F7F8FB", "#1C2029", fill);
        Set("Surface", "#FFFFFF", "#202738", fill);
        Set("Subtle", "#F6F8FB", "#19202D", fill);
        Set("Stroke", "#CAD2E3", "#3A414F", ink);
        Set("Divider", "#E3E8F1", "#333944", ink);
        Set("Ink", "#171E31", "#F1F5FD", ink);
        Set("Muted", "#596680", "#B6C2D4", ink);
        Set("HoverFill", "#120D4885", "#15FFFFFF", fill);
        Set("Good", "#077556", "#67E2B4", ink);
        Set("Caution", "#955200", "#FFCB80", ink);
        Set("Fault", "#B52D44", "#FF9DAC", ink);
        // Keep the selected swatch's hue. Clamp luminance for white button text
        // and for colored text on each theme's selection background.
        static double L(Color c)
        {
            static double F(byte b) => b <= 10 ? b / 3294.6 : Math.Pow((b / 255d + .055) / 1.055, 2.4);
            return .2126 * F(c.R) + .7152 * F(c.G) + .0722 * F(c.B);
        }
        static Color Mix(Color a, Color b, double amount) => Color.FromRgb(
            (byte)(a.R + (b.R - a.R) * amount), (byte)(a.G + (b.G - a.G) * amount), (byte)(a.B + (b.B - a.B) * amount));
        var seed = _primary == Color.FromRgb(33,150,243) ? Color.FromRgb(40,70,220) : _primary;
        var strong = seed;
        var bright = seed;
        while (L(strong) > .124) strong = Mix(strong, Colors.Black, .07);
        while (L(bright) < .55) bright = Mix(bright, Colors.White, .10);
        var tint = Mix(Color.FromRgb(35,40,50), bright, .14);
        Set("Accent", strong.ToString(), bright.ToString(), ink);
        Set("AccentFill", strong.ToString(), bright.ToString(), SystemColors.HighlightColor);
        Set("OnAccent", "#FFFFFF", "#101827", SystemColors.HighlightTextColor);
        Set("ImportFill", strong.ToString(), strong.ToString(), SystemColors.HighlightColor);
        Set("ImportInk", "#FFFFFF", "#FFFFFF", SystemColors.HighlightTextColor);
        Set("Selection", Mix(Colors.White, seed,.14).ToString(), tint.ToString(), SystemColors.HighlightColor);
        Set("SelectedInk", strong.ToString(), bright.ToString(), SystemColors.HighlightTextColor);
        Set("SelectedText", "#142942","#FFFFFF",SystemColors.HighlightTextColor);
        // Rows retain semantic cell colors. Use the system window/text pair
        // for contrast themes and keep the selection bar visible.
        Set("RowSelection", Mix(Colors.White, seed, .14).ToString(), tint.ToString(), fill);
        Set("Mist",Mix(Colors.White,seed,.088).ToString(),Mix(Color.FromRgb(37,42,52),seed,.10).ToString(),fill);
        Set("Outline",Mix(Colors.White, seed, .45).ToString(),Mix(tint,bright,.65).ToString(),SystemColors.HighlightColor);
        Set("Track", "#E2E6EF", "#39445B", fill);
        Set("LinkLine", "#8FD7BB","#3C957E",ink);
        Set("SoftFill", Mix(Colors.White,seed,.10).ToString(),tint.ToString(),SystemColors.HighlightColor);
        Set("Trace","#3184E5","#73B9FF", Colors.Transparent);
        Set("TraceTwo","#00A99D","#44D6CC",Colors.Transparent);
    }
}
