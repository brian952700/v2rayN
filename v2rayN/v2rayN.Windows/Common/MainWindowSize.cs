namespace v2rayN.Common;

// Retain the normal size separately from the visible state, including while in the tray.
internal sealed class MainWindowSize
{
    private readonly DispatcherTimer _save = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(650)
    };
    public bool Loaded { get; set; }
    public WindowState VisibleState { get; private set; } = WindowState.Normal;

    public void Initialize(Window window, bool startHidden)
    {
        var saved = ConfigTextHandler.GetWindowSizeItem(window.GetType().Name);
        var work = SystemParameters.WorkArea;
        window.Width = Math.Clamp(saved?.Width ?? window.Width, window.MinWidth, Math.Max(window.MinWidth, work.Width));
        window.Height = Math.Clamp(saved?.Height ?? window.Height, window.MinHeight, Math.Max(window.MinHeight, work.Height));
        if (saved?.IsMaximized == true)
        {
            VisibleState = WindowState.Maximized;
            if (!startHidden) window.WindowState = VisibleState;
        }

        window.SizeChanged += (_, _) => Remember(window);
        window.StateChanged += (_, _) => Remember(window);
        window.Closed += (_, _) => _save.Stop();
        _save.Tick += async (_, _) =>
        {
            _save.Stop();
            await ConfigTextHandler.SaveConfig();
        };
    }

    public void Remember(Window window)
    {
        if (!Loaded || window.WindowState == WindowState.Minimized) return;
        var normal = window.RestoreBounds;
        var maximized = window.WindowState == WindowState.Maximized;
        var width = maximized && !normal.IsEmpty ? normal.Width : window.Width;
        var height = maximized && !normal.IsEmpty ? normal.Height : window.Height;
        if (!double.IsFinite(width) || !double.IsFinite(height) ||
            width < window.MinWidth || height < window.MinHeight) return;

        VisibleState = window.WindowState;
        var name = window.GetType().Name;
        var item = ConfigTextHandler.GetWindowSizeItem(name);
        if (item?.Width == (int)width && item.Height == (int)height && item.IsMaximized == maximized) return;

        // Update memory immediately for a quick exit, defer disk I/O until resizing stops.
        ConfigTextHandler.SaveWindowSizeItem(name, width, height);
        ConfigTextHandler.GetWindowSizeItem(name)!.IsMaximized = maximized;
        _save.Stop();
        _save.Start();
    }
}
