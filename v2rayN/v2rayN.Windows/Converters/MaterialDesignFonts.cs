using System.Windows.Media;

namespace v2rayN.Converters;

public static class MaterialDesignFonts
{
    // Called after InitApp: App.xaml resources can load before there is a configuration.
    public static void Apply()
    {
        var ui = ConfigTextHandler.Config.UiItem;
        var script = ui.CurrentLanguage?.ToLowerInvariant() switch
        {
            "zh-hans" or "zh-cn" or "zh-sg" => "Noto Sans SC, Microsoft YaHei UI, Microsoft YaHei",
            "zh-hant" or "zh-tw" or "zh-hk" => "Microsoft JhengHei UI, Microsoft JhengHei",
            "ja" or "ja-jp" => "Yu Gothic UI, Meiryo UI",
            "ko" or "ko-kr" => "Malgun Gothic",
            _ => "Microsoft YaHei UI, Microsoft JhengHei UI, Yu Gothic UI"
        };
        var faces = $"Segoe UI Variable Text, Segoe UI, {script}";
        FontFamily family = new(faces);
        if (!string.IsNullOrWhiteSpace(ui.CurrentFontFamily))
        {
            try
            {
                var directory = new Uri(Path.GetFullPath(Utils.GetFontsPath()) + Path.DirectorySeparatorChar);
                family = new FontFamily(directory, $"./#{ui.CurrentFontFamily}, {faces}");
            }
            catch (Exception ex)
            {
                Logging.SaveLog("LoadFont", ex);
            }
        }
        Application.Current.Resources["UiTypeface"] = family;
    }
}
