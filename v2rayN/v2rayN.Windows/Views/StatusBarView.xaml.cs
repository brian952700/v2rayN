using System.Windows.Controls;
using v2rayN.Manager;

namespace v2rayN.Views;

public partial class StatusBarView
{
    private static Config _config;

    public StatusBarView()
    {
        InitializeComponent();
        _config = ConfigTextHandler.Config;

        menuExit.Click += menuExit_Click;
        SizeChanged += (_, _) => Fit();
        Loaded += (_, _) => Fit();
        traffic.SizeChanged += (_, _) => Traffic();

        this.WhenActivated(disposables =>
        {
            //system proxy
            this.OneWayBind(ViewModel, vm => vm.BlSystemProxyClear, v => v.menuSystemProxyClear.IsChecked).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlSystemProxySet, v => v.menuSystemProxySet.IsChecked).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlSystemProxyNothing, v => v.menuSystemProxyNothing.IsChecked).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlSystemProxyPac, v => v.menuSystemProxyPac.IsChecked).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SystemProxyClearCmd, v => v.menuSystemProxyClear).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SystemProxySetCmd, v => v.menuSystemProxySet).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SystemProxyNothingCmd, v => v.menuSystemProxyNothing).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SystemProxyPacCmd, v => v.menuSystemProxyPac).DisposeWith(disposables);

            //tray menu
            this.BindCommand(ViewModel, vm => vm.AddServerViaClipboardCmd, v => v.menuAddServerViaClipboard2).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaScanCmd, v => v.menuAddServerViaScan2).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateCmd, v => v.menuSubUpdate2).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateViaProxyCmd, v => v.menuSubUpdateViaProxy2).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.CopyProxyCmdToClipboardCmd, v => v.menuCopyProxyCmdToClipboard).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.RunningServerToolTipText, v => v.tbNotify.ToolTipText).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotifyLeftClickCmd, v => v.tbNotify.LeftClickCommand).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.ConnectionState, v => v.stateLabel.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ConnectionTone, v => v.stateDot.Tag).DisposeWith(disposables);
            //status bar
            this.WhenAnyValue(v => v.ViewModel.EnableTun, v => v.ViewModel.SystemProxySelected, v => v.ViewModel.ConnectionTone)
                .ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Traffic()).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableTun, v => v.togEnableTun.IsChecked).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.SystemProxySelected, v => v.cmbSystemProxy.SelectedIndex).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.RoutingItems, v => v.cmbRoutings2.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedRouting, v => v.cmbRoutings2.SelectedItem).DisposeWith(disposables);

            ViewModel.SetClipboardDataInteraction.RegisterHandler(interaction =>
            {
                var strData = interaction.Input;
                WindowsUtils.SetClipboardData(strData);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.DispatcherRefreshIconInteraction.RegisterHandler(interaction =>
            {
                Application.Current?.Dispatcher.Invoke(async () => await RefreshIcon(), DispatcherPriority.Normal);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);
        });

        _ = RefreshIcon();
    }

    private async Task RefreshIcon()
    {
        tbNotify.Icon = await WindowsManager.Instance.GetNotifyIcon(_config);
        Application.Current.MainWindow?.Icon = WindowsManager.Instance.GetAppIcon(_config);
    }

    private async void menuExit_Click(object sender, RoutedEventArgs e)
    {
        tbNotify.Dispose();
        await AppManager.Instance.AppExitAsync(true);
    }

    private void TestCurrent(object sender, RoutedEventArgs e) => _ = ViewModel?.TestServerAvailability();

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == FontSizeProperty && IsInitialized) Fit();
    }

    private bool? _stacked;
    private (double Width, double Font, bool Low, string Language)? _lastLayout;

    internal void Fit()
    {
        var width = ActualWidth;
        var narrow = width < 850 || FontSize > 16 || System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "zh";
        var shell = Window.GetWindow(this);
        var low = (shell?.ActualHeight > 0 ? shell.ActualHeight : shell?.Height ?? 860) < 740;
        var layout = (width, FontSize, low, CultureInfo.CurrentUICulture.Name);
        if (_lastLayout == layout) return;
        _lastLayout = layout;
        surface.Padding = new Thickness(narrow ? 16 : 28, 0, narrow ? 16 : 28, low ? 10 : 24);
        connection.MinHeight = low ? 82 : 126;
        policyRow.Margin = new Thickness(0, low ? 9 : 16, 0, 0);
        localText.FontSize = narrow || low ? 17 : 20;
        local.MaxWidth = narrow ? 125 : 180;
        identity.MaxWidth = Math.Clamp(width * .34, 138, 370);
        txtRunningServerDisplay.FontSize = narrow || low ? 21 : 28;
        txtRunningInfoDisplay.FontSize = narrow || low ? 36 : 52;
        ChoiceLabel.SetText(cmbSystemProxy, narrow ? null : ResUI.menuSystemproxy);
        ChoiceLabel.SetText(cmbRoutings2, narrow ? null : ResUI.menuRouting);
        var extra = Math.Max(0, FontSize - 14);
        var chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        // Leave room for the longest proxy caption, the optional prefix and the chevron.
        var proxyWidth = chinese ? (narrow ? 8 : 12) * Math.Max(14, FontSize) + (narrow ? 48 : 58) : 234 + extra * 10;
        // Give traffic its own line if the controls leave too little room.
        // Use the available panel width, including when the rail is expanded.
        var stacked = width < (chinese ? 600 : 696) + extra * 17;
        if (_stacked != stacked)
        {
            _stacked = stacked;
            Grid.SetColumnSpan(traffic, stacked ? 4 : 1);
            traffic.Margin = new Thickness(0, 0, 0, stacked ? 6 : 0);
            Grid.SetRow(togEnableTun, stacked ? 1 : 0);
            Grid.SetRow(cmbSystemProxy, stacked ? 1 : 0);
            Grid.SetRow(cmbRoutings2, stacked ? 1 : 0);
            policyRow.ColumnDefinitions[0].Width = new GridLength(stacked ? 0 : 1, GridUnitType.Star);
            policyRow.ColumnDefinitions[2].Width = stacked ? new GridLength(9, GridUnitType.Star) : GridLength.Auto;
            policyRow.ColumnDefinitions[3].Width = stacked ? new GridLength(11, GridUnitType.Star) : GridLength.Auto;
        }
        cmbSystemProxy.Width = stacked ? double.NaN : proxyWidth;
        cmbRoutings2.Width = stacked ? double.NaN : narrow ? 208 + extra * 8 : 234 + extra * 10;
        Traffic();
    }

    private (bool Small, bool Compact, string? Tone, ESysProxyType Proxy, bool Tun, string Language)? _lastTraffic;

    private void Traffic()
    {
        if (ViewModel == null) return;
        var small = traffic.ActualWidth < 23 * FontSize;
        var compact = traffic.ActualWidth < 8 * FontSize;
        var proxy = (ESysProxyType)ViewModel.SystemProxySelected;
        var tun = ViewModel.EnableTun;
        var tone = ViewModel.ConnectionTone;
        var state = (small, compact, tone, proxy, tun, CultureInfo.CurrentUICulture.Name);
        if (_lastTraffic == state) return;
        _lastTraffic = state;

        var unmanaged = !tun && proxy is ESysProxyType.ForcedClear or ESysProxyType.Unchanged;
        var color = tone == "Error" ? "Fault" : unmanaged ? "Caution" : tone == "Good" ? "Good" : "Muted";
        traffic.SetResourceReference(TextBlock.ForegroundProperty, color);
        var (full, brief) = tone == "Error"
            ? (R3Text.Pick("启动失败，请查看运行日志", "Startup failed. Check the log."), R3Text.Pick("启动失败", "Failed"))
            : tun ? (R3Text.Pick("TUN 已开启", "TUN enabled"), R3Text.Pick("已开启", "TUN on"))
            : proxy switch
            {
                ESysProxyType.ForcedChange => (R3Text.Pick("系统代理已启用", "System proxy enabled"), R3Text.Pick("已启用", "Proxy on")),
                ESysProxyType.Pac => (R3Text.Pick("PAC 自动代理已启用", "PAC enabled"), R3Text.Pick("PAC 开启", "PAC on")),
                ESysProxyType.Unchanged => (R3Text.Pick("TUN 关闭，沿用当前系统代理", "System proxy unchanged"), R3Text.Pick(compact ? "未更改" : "系统代理未更改", "Unchanged")),
                _ => (R3Text.Pick("系统流量尚未接管：TUN 关闭，系统代理已清除", "TUN off · system proxy cleared"),
                      R3Text.Pick(compact ? "未接管" : "系统流量尚未接管", "Proxy off"))
            };
        traffic.Text = small ? brief : full;
        traffic.ToolTip = full;
        System.Windows.Automation.AutomationProperties.SetName(traffic, full);
    }
}
